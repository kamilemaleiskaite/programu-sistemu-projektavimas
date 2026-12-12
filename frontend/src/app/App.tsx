// Application shell: shows the join screen until a display name is chosen, then the chat.
// Routing is a two-state switch; the chat screen unmounts on Leave, which closes the WebSocket.
import { useState } from "react";
import { ChatPage } from "@features/chat/ChatPage";
import { JoinPage } from "@features/join/JoinPage";

export function App() {
  const [displayName, setDisplayName] = useState<string | null>(null);

  return displayName ? (
    <ChatPage displayName={displayName} onLeave={() => setDisplayName(null)} />
  ) : (
    <JoinPage onJoin={setDisplayName} />
  );
}
