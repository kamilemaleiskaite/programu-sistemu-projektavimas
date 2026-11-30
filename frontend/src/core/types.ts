// Wire types for the shared-room API (snake_case JSON, as sent by the backend).

export interface ErrorResponse {
  error: string;
  message: string;
  details?: Record<string, string>;
}

export interface Conversation {
  id: number;
  type: "CHANNEL";
  name: string;
  description?: string | null;
  last_seq: number;
}

export interface ConversationPage {
  items: Conversation[];
}

export interface Sender {
  display_name: string;
}

export interface Message {
  id: number;
  conversation_id: number;
  sender: Sender | null;
  client_message_id: string;
  seq: number;
  type: "TEXT";
  body: string;
  created_at: string;
}

export interface MessagePage {
  items: Message[];
  has_more: boolean;
}

export interface SendMessageRequest {
  client_message_id: string;
  display_name: string;
  body: string;
}

// ---- WebSocket frames: every frame is {type, ts, payload}
export type WsServerEvent =
  | { type: "message.created"; ts: string; payload: { message: Message } }
  | { type: "member.joined" | "member.left"; ts: string; payload: { conversation_id: number; user: Sender } }
  | { type: "presence.snapshot"; ts: string; payload: { online: string[] } }
  | { type: "error"; ts: string; payload: { code: string; message: string } };

export type WsClientEvent = { type: "presence.heartbeat"; ts: string; payload: { idle: boolean } };

export const DISPLAY_NAME_MAX = 24;
export const MESSAGE_MAX = 4000;
export const PAGE_SIZE = 50;
