// State store for the shared room: history, pending sends, presence and join/leave notices.
// Ordering follows the server-assigned seq (REL-04); sends are idempotent via client_message_id (REL-03).
import { useCallback, useEffect, useReducer, useRef } from "react";
import { api, ApiError } from "./http";
import { RealtimeClient, type ConnectionState } from "./realtime";
import { newClientMessageId } from "./ids";
import { PAGE_SIZE, type Conversation, type Message, type WsServerEvent } from "./types";

export interface PendingMessage {
  client_message_id: string;
  body: string;
  created_at: string;
  status: "sending" | "failed";
  error?: string;
}

export interface Notice {
  id: string;
  text: string;
  ts: string;
}

export type TimelineEntry =
  | { kind: "message"; key: string; message: Message }
  | { kind: "notice"; key: string; notice: Notice };

interface State {
  room: Conversation | null;
  messages: Message[]; // sorted by seq ascending
  pending: PendingMessage[];
  notices: Notice[];
  online: string[];
  hasMore: boolean;
  loadingOlder: boolean;
  connection: ConnectionState;
  loadError: string | null;
}

type Action =
  | { type: "room"; room: Conversation }
  | { type: "loadError"; error: string }
  | { type: "messages"; messages: Message[]; hasMore?: boolean }
  | { type: "loadingOlder"; value: boolean }
  | { type: "pending"; pending: PendingMessage }
  | { type: "pendingFailed"; id: string; error: string }
  | { type: "notice"; notice: Notice }
  | { type: "online"; online: string[] }
  | { type: "connection"; state: ConnectionState };

const initialState: State = {
  room: null,
  messages: [],
  pending: [],
  notices: [],
  online: [],
  hasMore: false,
  loadingOlder: false,
  connection: "connecting",
  loadError: null
};

function mergeMessages(current: Message[], incoming: Message[]): Message[] {
  const byId = new Map(current.map((m) => [m.id, m]));
  for (const m of incoming) byId.set(m.id, m);
  return [...byId.values()].sort((a, b) => a.seq - b.seq);
}

function reducer(state: State, action: Action): State {
  switch (action.type) {
    case "room":
      return { ...state, room: action.room, loadError: null };
    case "loadError":
      return { ...state, loadError: action.error };
    case "messages": {
      const confirmed = new Set(action.messages.map((m) => m.client_message_id));
      return {
        ...state,
        messages: mergeMessages(state.messages, action.messages),
        // A confirmed message replaces its pending copy (dedupe by client_message_id).
        pending: state.pending.filter((p) => !confirmed.has(p.client_message_id)),
        hasMore: action.hasMore ?? state.hasMore
      };
    }
    case "loadingOlder":
      return { ...state, loadingOlder: action.value };
    case "pending":
      return {
        ...state,
        pending: [...state.pending.filter((p) => p.client_message_id !== action.pending.client_message_id), action.pending]
      };
    case "pendingFailed":
      return {
        ...state,
        pending: state.pending.map((p) => (p.client_message_id === action.id ? { ...p, status: "failed", error: action.error } : p))
      };
    case "notice":
      return { ...state, notices: [...state.notices, action.notice] };
    case "online":
      return { ...state, online: [...action.online].sort((a, b) => a.localeCompare(b)) };
    case "connection":
      return { ...state, connection: action.state };
  }
}

/** Interleaves join/leave notices with messages by time, keeping messages in seq order. */
export function buildTimeline(messages: Message[], notices: Notice[]): TimelineEntry[] {
  const entries: TimelineEntry[] = [];
  let n = 0;
  for (const message of messages) {
    while (n < notices.length && notices[n].ts < message.created_at) {
      entries.push({ kind: "notice", key: notices[n].id, notice: notices[n] });
      n += 1;
    }
    entries.push({ kind: "message", key: `m${message.id}`, message });
  }
  for (; n < notices.length; n += 1) entries.push({ kind: "notice", key: notices[n].id, notice: notices[n] });
  return entries;
}

function errorText(error: unknown): string {
  return error instanceof ApiError ? error.message : "Something went wrong.";
}

export function useChatRoom(displayName: string) {
  const [state, dispatch] = useReducer(reducer, initialState);
  const stateRef = useRef(state);
  stateRef.current = state;

  /** Fetches everything after the last seen seq, oldest first, until has_more is false. */
  const catchUp = useCallback(async () => {
    const room = stateRef.current.room;
    if (!room) return;
    let after = stateRef.current.messages.at(-1)?.seq ?? 0;
    for (;;) {
      const page = await api.listMessages(room.id, { after_seq: after, limit: PAGE_SIZE });
      if (page.items.length) dispatch({ type: "messages", messages: page.items });
      if (!page.has_more || !page.items.length) break;
      after = page.items[page.items.length - 1].seq;
    }
  }, []);

  // Initial load: the first (and only) room plus its newest page.
  useEffect(() => {
    let cancelled = false;
    (async () => {
      try {
        const rooms = await api.listConversations();
        const room = rooms.items[0];
        if (!room) throw new ApiError(404, "NOT_FOUND", "There is no chat room yet.");
        if (cancelled) return;
        dispatch({ type: "room", room });
        const page = await api.listMessages(room.id, { limit: PAGE_SIZE });
        if (!cancelled) dispatch({ type: "messages", messages: page.items, hasMore: page.has_more });
      } catch (error) {
        if (!cancelled) dispatch({ type: "loadError", error: errorText(error) });
      }
    })();
    return () => {
      cancelled = true;
    };
  }, []);

  // Realtime connection for the lifetime of the chat screen.
  useEffect(() => {
    const onEvent = (event: WsServerEvent) => {
      const roomId = stateRef.current.room?.id;
      switch (event.type) {
        case "message.created":
          if (roomId === undefined || event.payload.message.conversation_id === roomId) {
            dispatch({ type: "messages", messages: [event.payload.message] });
          }
          break;
        case "member.joined":
        case "member.left":
          dispatch({
            type: "notice",
            notice: {
              id: `${event.type}-${event.ts}-${event.payload.user.display_name}`,
              ts: event.ts,
              text: `${event.payload.user.display_name} ${event.type === "member.joined" ? "joined" : "left"} the chat`
            }
          });
          break;
        case "presence.snapshot":
          dispatch({ type: "online", online: event.payload.online });
          break;
        case "error":
          console.warn("WebSocket error frame", event.payload);
          break;
      }
    };
    const client = new RealtimeClient(displayName, {
      onEvent,
      onStateChange: (s) => dispatch({ type: "connection", state: s }),
      onOpen: (isReconnect) => {
        if (isReconnect) catchUp().catch(() => undefined);
      }
    });
    client.start();
    return () => client.stop();
  }, [displayName, catchUp]);

  const loadOlder = useCallback(async () => {
    const { room, messages, loadingOlder, hasMore } = stateRef.current;
    if (!room || loadingOlder || !hasMore || !messages.length) return;
    dispatch({ type: "loadingOlder", value: true });
    try {
      const page = await api.listMessages(room.id, { before_seq: messages[0].seq, limit: PAGE_SIZE });
      dispatch({ type: "messages", messages: page.items, hasMore: page.has_more });
    } finally {
      dispatch({ type: "loadingOlder", value: false });
    }
  }, []);

  const deliver = useCallback(
    async (pending: PendingMessage) => {
      const room = stateRef.current.room;
      if (!room) return;
      dispatch({ type: "pending", pending: { ...pending, status: "sending", error: undefined } });
      try {
        const message = await api.sendMessage(room.id, {
          client_message_id: pending.client_message_id,
          display_name: displayName,
          body: pending.body
        });
        dispatch({ type: "messages", messages: [message] });
      } catch (error) {
        dispatch({ type: "pendingFailed", id: pending.client_message_id, error: errorText(error) });
      }
    },
    [displayName]
  );

  const send = useCallback(
    (body: string) =>
      deliver({ client_message_id: newClientMessageId(), body, created_at: new Date().toISOString(), status: "sending" }),
    [deliver]
  );

  /** Retries with the same client_message_id, so the server never stores a duplicate. */
  const retry = useCallback(
    (clientMessageId: string) => {
      const pending = stateRef.current.pending.find((p) => p.client_message_id === clientMessageId);
      if (pending) deliver(pending);
    },
    [deliver]
  );

  return { ...state, send, retry, loadOlder };
}
