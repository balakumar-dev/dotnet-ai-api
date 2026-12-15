import { Component, OnInit, OnDestroy, inject, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatSnackBarModule, MatSnackBar } from '@angular/material/snack-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ChatService } from '../../core/services/chat.service';
import { ChatMessage } from '../../core/models/chat.models';
import { ChatWindow } from '../../shared/components/chat-window/chat-window';
import { ChatInputBar } from '../../shared/components/chat-input-bar/chat-input-bar';

@Component({
  selector: 'app-general-chat',
  standalone: true,
  imports: [MatCardModule, MatButtonModule, MatIconModule, MatSnackBarModule, MatTooltipModule, ChatWindow, ChatInputBar],
  templateUrl: './general-chat.html',
  styleUrl: './general-chat.scss'
})
export class GeneralChat implements OnInit, OnDestroy {
  private readonly chatService = inject(ChatService);
  private readonly snackBar = inject(MatSnackBar);

  protected messages = signal<ChatMessage[]>([]);
  protected loading = signal(false);
  protected sessionId = signal<string | null>(null);

  ngOnInit(): void {
    this.startSession();
  }

  ngOnDestroy(): void {
    this.endSession();
  }

  private startSession(): void {
    this.chatService.createSession().subscribe({
      next: res => this.sessionId.set(res.sessionId),
      error: () => this.snackBar.open('Failed to start session', 'OK', { duration: 3000 })
    });
  }

  private endSession(): void {
    const id = this.sessionId();
    this.sessionId.set(null);
    if (id) {
      this.chatService.deleteSession(id).subscribe();
    }
  }

  protected sendMessage(text: string): void {
    const id = this.sessionId();
    if (!id) return;

    this.messages.update(msgs => [...msgs, {
      role: 'user',
      content: text,
      timestamp: new Date()
    }]);

    this.loading.set(true);

    this.chatService.sessionChat({ message: text, sessionId: id }).subscribe({
      next: res => {
        this.messages.update(msgs => [...msgs, {
          role: 'assistant',
          content: res.response,
          timestamp: new Date(),
          sources: res.sources
        }]);
        this.loading.set(false);
      },
      error: err => {
        const msg = err.status === 429
          ? 'Rate limit reached. Please wait a moment.'
          : err.error?.message || 'Something went wrong.';
        this.snackBar.open(msg, 'OK', { duration: 4000 });
        this.loading.set(false);
      }
    });
  }

  protected clearChat(): void {
    this.messages.set([]);
    this.endSession();
    this.startSession();
  }
}
