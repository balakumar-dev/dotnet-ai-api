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
| POST | `/api/chat/knowledge` | RAG chat (answers from uploaded documents) |
| POST | `/api/chat/analyze` | Structured topic analysis (JSON output) |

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
│   │   ├── ChatRequest.cs
│   │   ├── ChatResponse.cs
│   │   ├── DocumentIngestionResult.cs
│   │   ├── EmbeddingPurpose.cs
│   │   ├── GuardrailResult.cs
│   │   ├── KnowledgeChunk.cs
│   │   ├── KnowledgeDocumentInfo.cs
│   │   ├── KnowledgeSearchRequest.cs
│   │   ├── KnowledgeSearchResponse.cs
│   │   ├── RagChatResponse.cs
│   │   ├── RagCitationSource.cs
│   │   └── TopicAnalysis.cs
│   ├── Interfaces/
│   │   ├── IAIService.cs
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
    │   ├── GeminiEmbeddingService.cs
    │   ├── GeminiOptions.cs
    │   ├── GeminiService.cs
    │   ├── GuardrailOptions.cs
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

## Pending Phases

| Step | Feature |
|---|---|
| 9 | Chat History — stateful multi-turn conversations |
| 10 | AI Agents — tool use, multi-step reasoning (Semantic Kernel) |
| 11 | Angular UI — frontend for chat and document management |
| 12 | Production Hardening — logging, health checks, error handling |
| 13 | Testing — unit and integration tests |
| 14 | Docker — containerisation |
| 15 | Azure Deployment |
