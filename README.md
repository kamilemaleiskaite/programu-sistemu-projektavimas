# programu-sistemu-projektavimas

TeamChat: a live team chat built from the TeamChat design document
(`docs/TeamChat/Team Chat Design Document.pdf`) and its API contract (`docs/TeamChat/openapi.yaml`).

The current version has the basic functionality of the original chat experiment: pick a display name,
join one shared room ("general"), see the message history and who is online, and send messages that
everyone receives in real time. Messages are stored in PostgreSQL.

## Repository layout

```
backend/        .NET 9 server (REST API + WebSocket), structured as in design section 5
frontend/       React + TypeScript single-page app (Vite), structured as in design section 5.4.2
docs/
  LinkSpace/    our own design (LinkSpace)
  TeamChat/     the TeamChat design document, its evaluation and the API contract
experiments/    early prototypes (csharp-chat), not part of the app
docker-compose.yml
```

## Run everything with Docker

```powershell
docker compose up --build
```

Open `http://localhost:8080`. This starts PostgreSQL, the backend and the frontend (nginx). The database
schema is created automatically by the migrations on start-up.

## Run for development

1. **PostgreSQL** – either `docker compose up db` (and publish port 5432) or a local server with a
   `teamchat` database and user (password `teamchat`). Override the connection string with the environment
   variable `ConnectionStrings__TeamChat` if yours differs.
2. **Backend** – `cd backend; dotnet run --project src/TeamChat.Api` (listens on `http://localhost:5080`).
3. **Frontend** – `cd frontend; npm install; npm run dev`, then open `http://localhost:5173`.

Tests: `cd backend; dotnet test`.

## Backend structure (design 5.3–5.5)

| Project | Role |
|---|---|
| `TeamChat.Shared` | Shared kernel: domain event / EventBus ports, error types, JSON conventions, realtime ports |
| `TeamChat.Contexts` | Bounded contexts, each with a `Domain` and an `Application` layer: **Messaging** (conversations, messages, ordering by `seq`, idempotent sending) and **Presence** (who is online, in memory) |
| `TeamChat.Infrastructure` | Adapters for the ports: EF Core + PostgreSQL repositories and migrations, in-process EventBus, WebSocket connection registry, `RealtimeBroadcaster` |
| `TeamChat.Api` | REST controllers (`Controllers/`), WebSocket gateway, error responses; `Program.cs` is the composition root |

Sending a message follows design 5.7.1: `POST /api/v1/conversations/{id}/messages` →
`MessageService` locks the conversation, checks `client_message_id` for a retry, assigns the next `seq`
and saves in one transaction → after the commit `MessageSent` is published → `RealtimeBroadcaster`
pushes `message.created` to every open WebSocket.

## API (subset of `openapi.yaml`)

| Endpoint | Purpose |
|---|---|
| `GET /health` | Status, including the database |
| `GET /api/v1/conversations` | The rooms (for now only "general") |
| `GET /api/v1/conversations/{id}/messages?before_seq=&after_seq=&limit=` | History: newest first, or oldest first after `after_seq` (catch-up) |
| `POST /api/v1/conversations/{id}/messages` | Send `{client_message_id, display_name, body}`; 201 new, 200 if the id was already used |
| `GET /ws?display_name=` | Events: `message.created`, `member.joined`, `member.left`, `presence.snapshot`; client sends `presence.heartbeat` every 25 s |

Differences from the full contract, because there are no accounts yet: the sender is identified by the
display name instead of a signed-in user, and the WebSocket takes `display_name` instead of a ticket.
Accounts, channels, DMs, files, workflows and notifications are the next steps.
