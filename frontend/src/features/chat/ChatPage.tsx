import { useLayoutEffect, useMemo, useRef, useState, type FormEvent, type KeyboardEvent } from "react";
import { buildTimeline, useChatRoom } from "@core/roomStore";
import { MESSAGE_MAX } from "@core/types";
import { Avatar } from "@shared/ui/Avatar";
import { Button } from "@shared/ui/Button";
import { MessageItem, NoticeLine } from "@shared/ui/MessageItem";

const CONNECTION_LABEL = {
  connecting: "Connecting…",
  open: "Live",
  reconnecting: "Reconnecting…",
  closed: "Offline"
} as const;

export function ChatPage({ displayName, onLeave }: { displayName: string; onLeave: () => void }) {
  const room = useChatRoom(displayName);
  const timeline = useMemo(() => buildTimeline(room.messages, room.notices), [room.messages, room.notices]);
  const [draft, setDraft] = useState("");

  // Stick to the bottom for new messages; keep the reading position when older ones are prepended.
  const listRef = useRef<HTMLDivElement>(null);
  const firstSeq = room.messages[0]?.seq;
  const prevFirstSeq = useRef(firstSeq);
  const prevHeight = useRef(0);
  const atBottom = useRef(true);
  useLayoutEffect(() => {
    const list = listRef.current;
    if (!list) return;
    const prepended = prevFirstSeq.current !== undefined && firstSeq !== undefined && firstSeq < prevFirstSeq.current;
    if (prepended) list.scrollTop += list.scrollHeight - prevHeight.current;
    else if (atBottom.current) list.scrollTop = list.scrollHeight;
    prevFirstSeq.current = firstSeq;
    prevHeight.current = list.scrollHeight;
  }, [timeline, room.pending, firstSeq]);

  function onScroll() {
    const list = listRef.current;
    if (!list) return;
    atBottom.current = list.scrollHeight - list.scrollTop - list.clientHeight < 40;
    prevHeight.current = list.scrollHeight;
    if (list.scrollTop < 40) void room.loadOlder();
  }

  function submit(event?: FormEvent) {
    event?.preventDefault();
    const body = draft.trim();
    if (!body || !room.room) return;
    atBottom.current = true;
    void room.send(body);
    setDraft("");
  }

  function onKeyDown(event: KeyboardEvent<HTMLTextAreaElement>) {
    if (event.key === "Enter" && !event.shiftKey) {
      event.preventDefault();
      submit();
    }
  }

  return (
    <main className="chat-layout">
      <section className="chat">
        <header className="chat-header">
          <div>
            <h1># {room.room?.name ?? "chat"}</h1>
            {room.room?.description && <p className="muted">{room.room.description}</p>}
          </div>
          <span className={`connection connection-${room.connection}`}>{CONNECTION_LABEL[room.connection]}</span>
        </header>

        <div className="messages" ref={listRef} onScroll={onScroll}>
          {room.loadError && <p className="banner-error">{room.loadError}</p>}
          {room.hasMore && (
            <div className="load-older">
              <Button variant="ghost" onClick={() => void room.loadOlder()} disabled={room.loadingOlder}>
                {room.loadingOlder ? "Loading…" : "Load older messages"}
              </Button>
            </div>
          )}
          {!room.loadError && !room.hasMore && room.room && <p className="notice-line">This is the beginning of #{room.room.name}.</p>}

          {timeline.map((entry) =>
            entry.kind === "notice" ? (
              <NoticeLine key={entry.key} text={entry.notice.text} />
            ) : (
              <MessageItem
                key={entry.key}
                author={entry.message.sender?.display_name ?? "System"}
                body={entry.message.body}
                createdAt={entry.message.created_at}
                own={entry.message.sender?.display_name === displayName}
              />
            )
          )}
          {room.pending.map((p) => (
            <MessageItem
              key={p.client_message_id}
              author={displayName}
              body={p.body}
              createdAt={p.created_at}
              own
              status={p.status}
              error={p.error}
              onRetry={() => room.retry(p.client_message_id)}
            />
          ))}
        </div>

        <form className="composer" onSubmit={submit}>
          <textarea
            rows={1}
            placeholder={room.room ? `Message #${room.room.name}` : "Loading…"}
            maxLength={MESSAGE_MAX}
            value={draft}
            disabled={!room.room}
            onChange={(e) => setDraft(e.target.value)}
            onKeyDown={onKeyDown}
          />
          <Button type="submit" disabled={!draft.trim() || !room.room}>
            Send
          </Button>
        </form>
      </section>

      <aside className="online">
        <div className="online-me">
          <Avatar name={displayName} size={32} />
          <strong>{displayName}</strong>
          <Button variant="secondary" onClick={onLeave}>
            Leave
          </Button>
        </div>
        <h2>Online — {room.online.length}</h2>
        <ul>
          {room.online.map((name) => (
            <li key={name}>
              <Avatar name={name} size={28} />
              <span>{name}</span>
              <span className="presence-dot" aria-label="online" />
            </li>
          ))}
        </ul>
      </aside>
    </main>
  );
}
