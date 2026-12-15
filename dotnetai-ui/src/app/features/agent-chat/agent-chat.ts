import { Component, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatSnackBarModule, MatSnackBar } from '@angular/material/snack-bar';
import { MatChipsModule } from '@angular/material/chips';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ChatService } from '../../core/services/chat.service';
import { ChatMessage } from '../../core/models/chat.models';
import { ChatWindow } from '../../shared/components/chat-window/chat-window';
import { ChatInputBar } from '../../shared/components/chat-input-bar/chat-input-bar';

@Component({
  selector: 'app-agent-chat',
  standalone: true,
  imports: [MatCardModule, MatButtonModule, MatIconModule, MatSnackBarModule, MatChipsModule, MatTooltipModule, ChatWindow, ChatInputBar],
  templateUrl: './agent-chat.html',
  styleUrl: './agent-chat.scss'
})
export class AgentChat {
  private readonly chatService = inject(ChatService);
  private readonly snackBar = inject(MatSnackBar);

  protected messages = signal<ChatMessage[]>([]);
  protected loading = signal(false);

  protected sendMessage(text: string): void {
    this.messages.update(msgs => [...msgs, {
      role: 'user',
      content: text,
      timestamp: new Date()
    }]);

    this.loading.set(true);

    this.chatService.agentChat({ message: text }).subscribe({
      next: res => {
        this.messages.update(msgs => [...msgs, {
          role: 'assistant',
          content: res.response,
          timestamp: new Date(),
          toolsUsed: res.toolsUsed,
          iterations: res.iterations
        }]);
        this.loading.set(false);
      },
      error: err => {
        const msg = err.status === 429
          ? 'Rate limit reached. Please wait a moment.'
          : err.error?.message || 'Agent encountered an error.';
        this.snackBar.open(msg, 'OK', { duration: 4000 });
        this.loading.set(false);
      }
    });
  }

  protected clearChat(): void {
    this.messages.set([]);
  }
}
