import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiUrlService } from '../../../core/http/api-url.service';

export interface ChatRequest {
  message: string;
}

export interface ChatResponse {
  response: string;
}

export interface TopicAnalysis {
  summary: string;
  technologies: string[];
  difficulty: string;
}

@Injectable({ providedIn: 'root' })
export class ChatApiService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = inject(ApiUrlService);

  chat(request: ChatRequest): Observable<ChatResponse> {
    return this.http.post<ChatResponse>(this.apiUrl.resolve('chat'), request);
  }

  knowledgeChat(request: ChatRequest): Observable<ChatResponse> {
    return this.http.post<ChatResponse>(this.apiUrl.resolve('chat/knowledge'), request);
  }

  analyze(request: ChatRequest): Observable<TopicAnalysis> {
    return this.http.post<TopicAnalysis>(this.apiUrl.resolve('chat/analyze'), request);
  }
}