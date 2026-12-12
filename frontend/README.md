# TeamChat frontend

React + TypeScript single-page app (Vite). One shared live chat room: pick a display name, read the
history, send messages, see who is online.

## Run in development

Start the backend first (it listens on `http://localhost:5080`), then:

```powershell
cd frontend
npm install
npm run dev
```

Open `http://localhost:5173`. Vite proxies `/api`, `/ws` and `/health` to the backend; set
`TEAMCHAT_BACKEND` to point somewhere else.

## Build

```powershell
npm run build      # type-checks, then writes the static site to dist/
```

The `Dockerfile` builds the site and serves it with nginx, which proxies `/api`, `/ws` and `/health`
to the `backend` service on port 8080.

## Structure (design document, section 5.4.2)

| Folder | Contents |
|---|---|
| `src/app` | Application shell (join ↔ chat switch) and global styles |
| `src/features/join` | Display-name screen |
| `src/features/chat` | Chat room screen |
| `src/core` | REST client, WebSocket client with reconnection, room state store |
| `src/shared/ui` | Reusable components: button, input, avatar, message item |

Features use `core` and `shared/ui`, never each other; `core` never imports from `features`.
