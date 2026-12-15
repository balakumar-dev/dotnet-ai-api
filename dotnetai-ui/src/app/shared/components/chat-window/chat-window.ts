import { Component, input, AfterViewChecked, ElementRef, viewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatIconModule } from '@angular/material/icon';
import { ChatMessage } from '../../../core/models/chat.models';
import { MessageBubble } from '../message-bubble/message-bubble';

@Component({
  selector: 'app-chat-window',
  standalone: true,
  imports: [CommonModule, MatProgressSpinnerModule, MatIconModule, MessageBubble],
  templateUrl: './chat-window.html',
  styleUrl: './chat-window.scss'
})
export class ChatWindow implements AfterViewChecked {
  readonly messages = input<ChatMessage[]>([]);
  readonly loading = input<boolean>(false);

  private readonly scrollContainer = viewChild<ElementRef>('scrollContainer');

  ngAfterViewChecked(): void {
    this.scrollToBottom();
  }

  private scrollToBottom(): void {
    const el = this.scrollContainer();
    if (el) {
      el.nativeElement.scrollTop = el.nativeElement.scrollHeight;
    }
  }
}
