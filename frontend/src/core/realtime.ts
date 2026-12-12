// WebSocket client: one connection per tab, heartbeat every 25 s,
// reconnect with exponential backoff 1 s -> 30 s (REL-05).
import type { WsClientEvent, WsServerEvent } from "./types";

export type ConnectionState = "connecting" | "open" | "reconnecting" | "closed";

export interface RealtimeHandlers {
  onEvent: (event: WsServerEvent) => void;
  onStateChange: (state: ConnectionState) => void;
  /** Called after every successful (re)connect; `isReconnect` is false for the first one. */
  onOpen: (isReconnect: boolean) => void;
}

const HEARTBEAT_MS = 25_000;
const BACKOFF_MIN_MS = 1_000;
const BACKOFF_MAX_MS = 30_000;

export class RealtimeClient {
  private socket: WebSocket | null = null;
  private heartbeat: number | undefined;
  private retryTimer: number | undefined;
  private attempt = 0;
  private everOpened = false;
  private stopped = false;

  constructor(
    private readonly displayName: string,
    private readonly handlers: RealtimeHandlers
  ) {}

  start(): void {
    this.stopped = false;
    this.connect();
  }

  stop(): void {
    this.stopped = true;
    window.clearTimeout(this.retryTimer);
    window.clearInterval(this.heartbeat);
    if (this.socket) {
      this.socket.onclose = null;
      this.socket.close(1000, "left");
      this.socket = null;
    }
    this.handlers.onStateChange("closed");
  }

  private url(): string {
    const scheme = window.location.protocol === "https:" ? "wss" : "ws";
    return `${scheme}://${window.location.host}/ws?display_name=${encodeURIComponent(this.displayName)}`;
  }

  private connect(): void {
    this.handlers.onStateChange(this.everOpened ? "reconnecting" : "connecting");
    const socket = new WebSocket(this.url());
    this.socket = socket;

    socket.onopen = () => {
      const isReconnect = this.everOpened;
      this.everOpened = true;
      this.attempt = 0;
      this.handlers.onStateChange("open");
      this.heartbeat = window.setInterval(() => this.send({ type: "presence.heartbeat", ts: new Date().toISOString(), payload: { idle: false } }), HEARTBEAT_MS);
      this.handlers.onOpen(isReconnect);
    };

    socket.onmessage = (frame) => {
      try {
        this.handlers.onEvent(JSON.parse(String(frame.data)) as WsServerEvent);
      } catch {
        /* ignore malformed frames */
      }
    };

    socket.onclose = () => {
      window.clearInterval(this.heartbeat);
      this.socket = null;
      if (!this.stopped) this.scheduleReconnect();
    };
  }

  private scheduleReconnect(): void {
    const delay = Math.min(BACKOFF_MAX_MS, BACKOFF_MIN_MS * 2 ** this.attempt);
    this.attempt += 1;
    this.handlers.onStateChange("reconnecting");
    this.retryTimer = window.setTimeout(() => this.connect(), delay);
  }

  private send(event: WsClientEvent): void {
    if (this.socket?.readyState === WebSocket.OPEN) this.socket.send(JSON.stringify(event));
  }
}
