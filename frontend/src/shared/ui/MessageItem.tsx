import { Avatar } from "./Avatar";

export interface MessageItemProps {
  author: string;
  body: string;
  createdAt: string;
  own?: boolean;
  status?: "sending" | "failed";
  error?: string;
  onRetry?: () => void;
}

const timeFormat = new Intl.DateTimeFormat(undefined, { hour: "2-digit", minute: "2-digit" });

export function MessageItem({ author, body, createdAt, own, status, error, onRetry }: MessageItemProps) {
  return (
    <article className={`message${own ? " message-own" : ""}${status ? ` message-${status}` : ""}`}>
      <Avatar name={author} />
      <div className="message-content">
        <header>
          <strong>{author}</strong>
          <time dateTime={createdAt}>{timeFormat.format(new Date(createdAt))}</time>
          {status === "sending" && <span className="message-status">Sending…</span>}
          {status === "failed" && (
            <span className="message-status message-status-failed">
              Failed{error ? `: ${error}` : ""}
              {onRetry && (
                <button type="button" className="link-button" onClick={onRetry}>
                  Retry
                </button>
              )}
            </span>
          )}
        </header>
        <p>{body}</p>
      </div>
    </article>
  );
}

export function NoticeLine({ text }: { text: string }) {
  return <p className="notice-line">{text}</p>;
}
