import { createRoot } from "react-dom/client";
import { App } from "@app/App";
import "@app/styles.css";

// No <StrictMode>: its double-mounted effects would open, close and reopen the WebSocket in dev,
// which the server announces to everyone as a join/leave pair.
createRoot(document.getElementById("root")!).render(<App />);
