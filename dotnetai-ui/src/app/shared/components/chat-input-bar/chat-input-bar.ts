import { Component, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { TextFieldModule } from '@angular/cdk/text-field';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';

@Component({
  selector: 'app-chat-input-bar',
  standalone: true,
  imports: [FormsModule, TextFieldModule, MatFormFieldModule, MatInputModule, MatButtonModule, MatIconModule],
  templateUrl: './chat-input-bar.html',
  styleUrl: './chat-input-bar.scss'
})
export class ChatInputBar {
  readonly disabled = input<boolean>(false);
  readonly placeholder = input<string>('Type a message…');
  readonly send = output<string>();

  protected text = signal('');

  submit(): void {
    const msg = this.text().trim();
    if (!msg || this.disabled()) return;
    this.send.emit(msg);
    this.text.set('');
  }

  onKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      this.submit();
    }
  }
}
