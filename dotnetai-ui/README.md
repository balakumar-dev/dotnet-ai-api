# DotNet AI — Angular UI

Angular 22 frontend for the DotNet AI Knowledge Assistant.

## Tech Stack

| Technology | Version |
|---|---|
| Angular | 22 |
| Angular Material | 22 |
| Angular CLI | 22.1.8 |
| Node.js | 24 |
| Change Detection | Zoneless (`provideZonelessChangeDetection`) |

## Architecture

```
src/app/
├── core/
│   ├── models/
│   │   └── chat.models.ts          # ChatMessage, ChatRequest, AgentRequest/Response, CitationSource
│   └── services/
│       └── chat.service.ts         # HTTP client for all chat API endpoints
├── features/
│   ├── general-chat/               # Multi-turn session chat (lazy-loaded)
│   └── agent-chat/                 # Gemini ReAct agent chat (lazy-loaded)
├── shared/
│   └── components/
│       ├── chat-window/            # Scrollable message list + loading spinner
│       ├── message-bubble/         # Individual message bubble (user/assistant)
│       └── chat-input-bar/         # Textarea with auto-resize + send FAB
├── app.ts                          # Root shell with Material sidenav
├── app.html
├── app.routes.ts                   # Lazy-loaded routes
└── app.config.ts                   # Zoneless providers, HttpClient, Animations
```

## Pages

### General Chat (`/chat`)
- Creates a session on load (`POST /api/session`)
- Sends messages with session context (`POST /api/chat/session`)
- Displays RAG citation sources below assistant replies
- Handles 429 rate-limit errors with user-friendly snackbar

### AI Agent Chat (`/agent`)
- Sends requests to the Gemini ReAct agent (`POST /api/chat/agent`)
- Displays tool names used (chips) and iteration count on each reply
- Stateless — no session required

## Design

Black and white modern design system:
- **Sidenav**: `#111111` black with white text, white active item pill
- **User bubbles**: Black background, white text
- **Assistant bubbles**: White with grey border
- **Font**: Inter (Google Fonts)
- **Cards**: White, 12px radius, subtle shadow

## Development

### Prerequisites

```bash
node --version   # v24+
npm --version    # v12+
ng version       # 22.x
```

### Start the backend API first

```bash
# In DotNetAI.API directory
dotnet run
# API runs on http://localhost:5194
```

### Run the UI

```bash
cd dotnetai-ui
ng serve
# Opens at http://localhost:4200
```

The dev server proxies `/api/*` to `http://localhost:5194` via `proxy.conf.json`.

### Build

```bash
ng build                        # Production build
ng build --configuration=development  # Dev build with source maps
```

## API Endpoints Used

| Feature | Method | Endpoint |
|---|---|---|
| Create session | POST | `/api/session` |
| Delete session | DELETE | `/api/session/{id}` |
| Session chat | POST | `/api/chat/session` |
| Knowledge chat | POST | `/api/chat/knowledge` |
| Agent chat | POST | `/api/chat/agent` |

## Environment

The base URL is configured via `proxy.conf.json` for development. For production, update `baseUrl` in `chat.service.ts` or use Angular environment files.
