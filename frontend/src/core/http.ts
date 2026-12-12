// REST client for /api/v1. Errors arrive as the flat ErrorResponse {error, message, details}.
import type { ConversationPage, ErrorResponse, Message, MessagePage, SendMessageRequest } from "./types";

export const API_BASE = "/api/v1";

export class ApiError extends Error {
  constructor(
    public readonly status: number,
    public readonly code: string,
    message: string,
    public readonly details?: Record<string, string>
  ) {
    super(message);
  }

  /** Network failures and 5xx are worth retrying; 4xx are not. */
  get retryable(): boolean {
    return this.status === 0 || this.status >= 500 || this.status === 429;
  }
}

type Query = Record<string, string | number | undefined>;

function buildUrl(path: string, query?: Query): string {
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query ?? {})) {
    if (value !== undefined) params.set(key, String(value));
  }
  const qs = params.toString();
  return `${API_BASE}${path}${qs ? `?${qs}` : ""}`;
}

async function request<T>(path: string, init: { method?: string; body?: unknown; query?: Query } = {}): Promise<T> {
  let res: Response;
  try {
    res = await fetch(buildUrl(path, init.query), {
      method: init.method ?? "GET",
      headers: init.body !== undefined ? { "Content-Type": "application/json" } : undefined,
      body: init.body !== undefined ? JSON.stringify(init.body) : undefined
    });
  } catch {
    throw new ApiError(0, "NETWORK_ERROR", "Cannot reach the server.");
  }
  if (!res.ok) {
    let data: Partial<ErrorResponse> = {};
    try {
      data = await res.json();
    } catch {
      /* body was not JSON */
    }
    throw new ApiError(res.status, data.error ?? "INTERNAL_ERROR", data.message ?? "Something went wrong.", data.details);
  }
  return (await res.json()) as T;
}

export const api = {
  listConversations: () => request<ConversationPage>("/conversations"),

  /** No cursor: newest first. before_seq: older, newest first. after_seq: newer, oldest first. */
  listMessages: (conversationId: number, cursor: { before_seq?: number; after_seq?: number; limit?: number } = {}) =>
    request<MessagePage>(`/conversations/${conversationId}/messages`, { query: cursor }),

  sendMessage: (conversationId: number, body: SendMessageRequest) =>
    request<Message>(`/conversations/${conversationId}/messages`, { method: "POST", body })
};
