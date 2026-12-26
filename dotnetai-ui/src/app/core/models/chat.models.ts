export interface ChatRequest {
  message: string;
  sessionId?: string;
}

export interface TopicAnalysis {
  summary: string;
  technologies: string[];
  difficulty: string;
}

export interface CitationSource {
  fileName: string;
  chunkId: string;
  score: number;
}

export interface ChatResponse {
  response: string;
  sources?: CitationSource[];
}

export interface AgentRequest {
  message: string;
}

export interface AgentResponse {
  response: string;
  toolsUsed: string[];
  iterations: number;
}

export interface SessionResponse {
  sessionId: string;
}

export interface ChatMessage {
  role: 'user' | 'assistant';
  content: string;
  timestamp: Date;
  sources?: CitationSource[];
  toolsUsed?: string[];
  iterations?: number;
}
