# DotNetAI — AI Knowledge Assistant

## Overview

DotNetAI is a learning project that demonstrates how to build production-grade AI-powered applications using .NET 8, ASP.NET Core Web API, and Google Gemini. It covers LLMs, RAG (Retrieval-Augmented Generation), embeddings, and AI agents.

---

## Architecture

Clean Architecture with three projects:

```
DotNetAI.API           → Controllers, Program.cs, configuration
DotNetAI.Core          → Interfaces, DTOs, domain logic (no framework deps)
DotNetAI.Infrastructure → AI services, document processing, vector store
```

**Dependency rule:** API → Core ← Infrastructure

---

## Technology Stack

| Component | Technology |
|---|---|
| Runtime | .NET 8, ASP.NET Core Web API |
| Primary AI Provider | Google Gemini (free tier) |
| Fallback AI Provider | OpenAI (requires credits) |
| Embeddings | Gemini `gemini-embedding-001` |
| LLM Chat | Gemini `gemini-2.5-flash` |
| Vector Store | In-memory (cosine similarity) |
| PDF Extraction | UglyToad.PdfPig |
| Word Extraction | DocumentFormat.OpenXml |
| Rate Limiting | ASP.NET Core built-in rate limiter |
| API Docs | Swagger / Swashbuckle |

---

## Configuration

### appsettings.json

```json
{
  "AI": {
    "Provider": "Gemini",
    "MaxOutputTokens": 400,
    "Temperature": 0.3
  },
  "Gemini": {
    "Model": "gemini-2.5-flash",
    "EmbeddingModel": "gemini-embedding-001"
  },
  "OpenAI": {
    "Model": "gpt-4o-mini"
  },
  "Knowledge": {
    "DocumentsPath": "Knowledge",
    "ChunkSize": 2000,
    "ChunkOverlap": 80,
    "EmbeddingDelayMilliseconds": 4000,
    "MaxUploadBytes": 2097152,
    "RagTopK": 3,
    "MinimumSimilarityScore": 0.45
  },
  "Guardrails": {
    "Enabled": true,
    "MaxMessageLength": 1000,
    "BlockedPhrases": []
  }
}
```

### Switching AI Provider

Change `AI.Provider` to `"Gemini"` or `"OpenAI"`. No code changes required.

### API Keys (User Secrets — never commit)

```bash
dotnet user-secrets set "Gemini:ApiKey" "your-gemini-key"
dotnet user-secrets set "OpenAI:ApiKey" "your-openai-key"
```

---

## API Endpoints

### Chat

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/chat` | General AI chat (direct LLM) |
| POST | `/api/chat/knowledge` | RAG chat (answers from uploaded documents, with citations) |
| POST | `/api/chat/analyze` | Structured topic analysis (JSON output) |
| POST | `/api/chat/session` | Stateful multi-turn chat with session memory |
| DELETE | `/api/chat/session/{sessionId}` | Clear a conversation session |
| POST | `/api/chat/agent` | AI Agent with tool use (ReAct loop) |

#### POST /api/chat

```json
// Request
{ "message": "Explain async/await in C#" }

// Response
{ "response": "async and await are keywords..." }
```

#### POST /api/chat/knowledge

```json
// Request
{ "message": "How does JWT authentication work in this project?" }

// Response
{
  "response": "JWT authentication works through the following flow...",
  "sources": [
    { "fileName": "jwt-authentication.md", "chunkId": "jwt-authentication-01", "score": 0.775 },
    { "fileName": "inventory-api.md",      "chunkId": "inventory-api-01",      "score": 0.692 }
  ]
}
```

#### POST /api/chat/analyze

```json
// Request
{ "message": "Clean Architecture in .NET" }

// Response
{
  "summary": "Clean Architecture separates concerns into layers...",
  "technologies": ["C#", ".NET", "ASP.NET Core"],
  "difficulty": "Intermediate"
}
```

### Knowledge Base

| Method | Endpoint | Description |
|---|---|---|
| POST | `/api/knowledge/documents` | Upload a document (TXT, MD, PDF, DOCX) |
| GET  | `/api/knowledge/documents` | List all ingested documents |
| POST | `/api/knowledge/search`    | Semantic search over documents |

#### POST /api/chat/session

```json
// Turn 1 — start new session
{ "message": "My name is John.", "sessionId": null }

// Response
{ "response": "Nice to meet you, John!", "sessionId": "a1b2c3d4..." }

// Turn 2 — continue session
{ "message": "What is my name?", "sessionId": "a1b2c3d4..." }

// Response (AI remembers)
{ "response": "Your name is John.", "sessionId": "a1b2c3d4..." }
```

#### DELETE /api/chat/session/{sessionId}

Returns `204 No Content` on success, `404` if session not found.

#### POST /api/chat/agent

```json
// Request
{ "message": "Search for JWT authentication and summarize what you find." }

// Response
{
  "response": "Based on the knowledge base, JWT authentication works by...",
  "toolsUsed": ["search_knowledge_base"]
}
```

Agent tools available:
- `search_knowledge_base` — semantic search over uploaded documents
- `list_documents` — lists all ingested document file names

---

#### POST /api/knowledge/documents

- Content-Type: `multipart/form-data`
- Field: `file`
- Max size: 2 MB
- Supported formats: `.txt`, `.md`, `.pdf`, `.docx`

```json
// Response
{
  "documentId": "clean-architecture",
  "fileName": "clean-architecture.md",
  "chunkCount": 3,
  "createdDate": "2026-12-14T13:00:00Z"
}
```

#### POST /api/knowledge/search

```json
// Request
{ "query": "JWT token validation", "topK": 3 }

// Response
{
  "results": [
    { "document": "jwt-authentication.md", "chunkId": "jwt-authentication-01", "content": "...", "score": 0.82 }
  ]
}
```

---

## Business Rules

### Chat History (Session)

1. First call with `sessionId: null` creates a new session and returns a generated `sessionId`.
2. All subsequent calls with the same `sessionId` include full conversation history passed to Gemini.
3. Sessions are stored in-memory — they are lost on API restart.
4. `DELETE /api/chat/session/{sessionId}` removes the session explicitly.
5. Each session stores alternating `user` and `model` turns.

### AI Agent

1. User sends a message to `POST /api/chat/agent`.
2. Gemini is given two tool declarations: `search_knowledge_base` and `list_documents`.
3. If Gemini decides to call a tool, the agent executes it and sends the result back to Gemini.
4. The loop repeats until Gemini returns a final text response (max 5 iterations).
5. The response includes a `toolsUsed` list showing which tools were called.
6. If max iterations are reached without a final answer, a `502` error is returned.

### RAG Pipeline

1. User uploads a document → extracted, cleaned, chunked, embedded, stored in vector store.
2. User asks a question → question is embedded, cosine similarity search runs.
3. Chunks with score ≥ `MinimumSimilarityScore` (0.45) are passed as context to the LLM.
4. If no chunks meet the threshold, the system returns: *"I don't have enough information in the available documents to answer that."* — without calling the LLM.
5. If the knowledge base is empty, the same message is returned immediately.
6. Sources (file name, chunk ID, score) are always returned alongside the answer.

### Guardrails

Applied to all `/api/chat/*` endpoints before hitting the AI:

| Rule | Behaviour |
|---|---|
| Empty message | `400 Bad Request` |
| Message > 1000 characters | `400 Bad Request` |
| Blocked phrase match | `400 Bad Request` |
| Guardrails disabled (`Enabled: false`) | All messages pass through |

### Rate Limiting

- Policy: Fixed window, 10 requests per minute per IP.
- Applied to all `/api/chat/*` endpoints.
- Exceeding the limit returns `429 Too Many Requests`.

### Document Ingestion

- Supported formats: `.txt`, `.md`, `.pdf`, `.docx`
- Max upload size: 2 MB
- Text is cleaned (normalize whitespace, line endings) before chunking.
- Chunks: 2000 characters with 80-character overlap at word boundaries.
- Each chunk is individually embedded with a 4-second delay between calls (Gemini free-tier quota management).
- Re-uploading a document replaces all existing chunks for that document ID.

### Embedding Retry

- Up to 6 attempts per chunk.
- 20-second delay between retries on quota exceeded.
- Seeder failure does not crash the API — the app starts even if seeding fails.

---

## Seed Documents

Located in `DotNetAI.API/Knowledge/`. Loaded automatically on startup.

| File | Content |
|---|---|
| `clean-architecture.md` | Clean Architecture layers and patterns used in this project |
| `jwt-authentication.md` | JWT token flow and validation |
| `inventory-api.md` | Inventory API design (uses PostgreSQL) |

---

## Project Structure

```
DotNetAI/
├── DotNetAI.API/
│   ├── Controllers/
│   │   ├── ChatController.cs
│   │   └── KnowledgeController.cs
│   ├── Knowledge/                  ← seed documents
│   ├── Properties/launchSettings.json
│   ├── appsettings.json
│   └── Program.cs
│
├── DotNetAI.Core/
│   ├── Chunking/
│   │   └── DocumentChunker.cs
│   ├── DTOs/
│   │   ├── AgentRequest.cs
│   │   ├── AgentResponse.cs
│   │   ├── ChatRequest.cs
│   │   ├── ChatResponse.cs
│   │   ├── ConversationTurn.cs
│   │   ├── DocumentIngestionResult.cs
│   │   ├── EmbeddingPurpose.cs
│   │   ├── GuardrailResult.cs
│   │   ├── KnowledgeChunk.cs
│   │   ├── KnowledgeDocumentInfo.cs
│   │   ├── KnowledgeSearchRequest.cs
│   │   ├── KnowledgeSearchResponse.cs
│   │   ├── RagChatResponse.cs
│   │   ├── RagCitationSource.cs
│   │   ├── SessionedChatRequest.cs
│   │   ├── SessionedChatResponse.cs
│   │   └── TopicAnalysis.cs
│   ├── Interfaces/
│   │   ├── IAgentService.cs
│   │   ├── IAIService.cs
│   │   ├── IConversationChatService.cs
│   │   ├── IConversationStore.cs
│   │   ├── IDocumentChunker.cs
│   │   ├── IDocumentIngestionService.cs
│   │   ├── IDocumentTextExtractor.cs
│   │   ├── IEmbeddingService.cs
│   │   ├── IFileFormatExtractor.cs
│   │   ├── IGuardrailService.cs
│   │   ├── IKnowledgeSearchService.cs
│   │   ├── IRagChatService.cs
│   │   └── IVectorStore.cs
│   ├── Prompts/
│   │   ├── ChatPrompt.cs
│   │   ├── ChatPromptBuilder.cs
│   │   ├── IChatPromptBuilder.cs
│   │   └── PromptTemplates.cs
│   ├── Services/
│   │   └── KnowledgeSearchService.cs
│   ├── TextProcessing/
│   │   └── TextCleaner.cs
│   ├── Validation/
│   │   ├── TopicAnalysisParser.cs
│   │   └── TopicAnalysisValidator.cs
│   └── AiProviderException.cs
│
└── DotNetAI.Infrastructure/
    ├── AI/
    │   ├── AiOptions.cs
    │   ├── ConversationChatService.cs
    │   ├── GeminiAgentService.cs
    │   ├── GeminiEmbeddingService.cs
    │   ├── GeminiOptions.cs
    │   ├── GeminiService.cs
    │   ├── GuardrailOptions.cs
    │   ├── InMemoryConversationStore.cs
    │   ├── InMemoryVectorStore.cs
    │   ├── KeywordGuardrailService.cs
    │   ├── KnowledgeBaseSeeder.cs
    │   ├── KnowledgeOptions.cs
    │   ├── OpenAIOptions.cs
    │   ├── OpenAIService.cs
    │   └── RagChatService.cs
    └── Documents/
        ├── CompositeDocumentTextExtractor.cs
        ├── DocumentIngestionService.cs
        ├── PdfDocumentExtractor.cs
        ├── PlainTextDocumentExtractor.cs
        └── WordDocumentExtractor.cs
```

---

## Completed Phases

| Step | Feature | Status |
|---|---|---|
| 1 | Project setup, Clean Architecture, Gemini chat | ✅ Done |
| 2 | Prompt engineering, structured output (TopicAnalysis) | ✅ Done |
| 3 | Swagger, CORS, appsettings configuration | ✅ Done |
| 4 | Embeddings with Gemini `gemini-embedding-001` | ✅ Done |
| 5 | Document upload (TXT, MD, PDF, DOCX), ingestion pipeline | ✅ Done |
| 6 | RAG chat (`/api/chat/knowledge`) with similarity threshold | ✅ Done |
| 7 | RAG Citations — sources returned with every RAG response | ✅ Done |
| 8 | Guardrails — input validation, blocked phrases, rate limiting | ✅ Done |
| 9 | Chat History — stateful multi-turn sessions (in-memory) | ✅ Done |
| 10 | AI Agents — Gemini native function-calling, ReAct loop | ✅ Done |

| 10b | MCP Server — exposes knowledge base as MCP tools for Cursor/Claude Desktop | ✅ Done |
| 10c | Email Agent — reads job emails, generates AI reply drafts, sends on approval | ✅ Done |

## Pending Phases

| Step | Feature |
|---|---|
| 11 | Angular UI — frontend for chat and document management |
| 12 | Production Hardening — logging, health checks, error handling |
| 13 | Testing — unit and integration tests |
| 14 | Docker — containerisation |
| 15 | Azure Deployment |

---

## Email Agent

### Setup

**Step 1 — Enable App Password on your email account**

For **Gmail:**
1. Go to [myaccount.google.com/security](https://myaccount.google.com/security)
2. Enable 2-Step Verification (required)
3. Go to App Passwords → create one for "Mail"
4. Copy the 16-character password

For **Yahoo:**
1. Go to [account.yahoo.com/security](https://login.yahoo.com/account/security)
2. Generate an App Password for "Mail"

**Step 2 — Store credentials via User Secrets (never commit)**
```bash
cd DotNetAI.API
dotnet user-secrets set "Email:Username" "you@gmail.com"
dotnet user-secrets set "Email:Password" "your-16-char-app-password"
```

**Step 3 — Update your profile in appsettings.json**
```json
"JobSeeker": {
  "Name": "Your Full Name",
  "CurrentRole": "Software Developer",
  "YearsOfExperience": 3,
  "Skills": ["C#", ".NET", "ASP.NET Core", "SQL"],
  "PreferredRoles": ["Backend Developer", "Full Stack Developer"]
}
```

**For Yahoo Mail** — change the Email section:
```json
"Email": {
  "Provider": "Yahoo",
  "ImapHost": "imap.mail.yahoo.com",
  "ImapPort": 993,
  "SmtpHost": "smtp.mail.yahoo.com",
  "SmtpPort": 587
}
```

---

### Email Agent API Endpoints

| Method | Endpoint | Description |
|---|---|---|
| GET | `/api/email/inbox?count=20` | Fetch recent emails from inbox |
| POST | `/api/email/analyze/{messageId}` | AI analyzes one email, extracts job details |
| POST | `/api/email/drafts` | AI generates a draft reply, saves for review |
| GET | `/api/email/drafts` | List all pending and sent drafts |
| GET | `/api/email/drafts/{draftId}` | Get a specific draft |
| PUT | `/api/email/drafts/{draftId}` | Edit draft body before sending |
| POST | `/api/email/drafts/{draftId}/send` | Send the approved draft |

---

### Workflow

```
1. GET  /api/email/inbox           → see your job emails
2. POST /api/email/analyze/{id}    → AI tells you: company, role, skills required
3. POST /api/email/drafts          → AI writes a professional reply draft
4. GET  /api/email/drafts/{id}     → review the draft
5. PUT  /api/email/drafts/{id}     → (optional) edit subject or body
6. POST /api/email/drafts/{id}/send → YOU approve → email is sent
```

**Safety:** The AI never sends autonomously. Every email requires explicit `POST .../send` approval.

---

### Example: Create Draft

```json
POST /api/email/drafts
{
  "email": {
    "messageId": "12345",
    "from": "hr@company.com",
    "subject": "Senior .NET Developer Opportunity",
    "body": "Hi, we have an exciting role for a Senior .NET Developer...",
    "receivedAt": "2026-12-14T10:00:00Z"
  }
}
```

Response:
```json
{
  "draftId": "a1b2c3d4...",
  "to": "hr@company.com",
  "subject": "Re: Senior .NET Developer Opportunity",
  "body": "Dear Hiring Team,\n\nThank you for reaching out...",
  "analysis": {
    "isJobRelated": true,
    "companyName": "Company Name",
    "roleName": "Senior .NET Developer",
    "requiredSkills": ["C#", ".NET", "ASP.NET Core"]
  },
  "status": "Pending"
}
```
