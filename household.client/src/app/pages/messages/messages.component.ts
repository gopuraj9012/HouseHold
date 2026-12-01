import { AvatarComponent } from '../../shared/avatar.component';
import { Component, DestroyRef, ElementRef, computed, effect, inject, input, OnInit, signal, viewChild } from '@angular/core';
import { DatePipe } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { openReport } from '../../shared/report-dialog.component';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { problemMessage } from '../../core/errors';
import { ChatMessage, Conversation } from '../../core/models';
import { RealtimeService } from '../../core/realtime.service';

@Component({
  selector: 'app-messages',
  imports: [RouterLink, DatePipe, ReactiveFormsModule, AvatarComponent, MatButtonModule, MatFormFieldModule, MatIconModule, MatInputModule],
  templateUrl: './messages.component.html',
  styleUrl: './messages.component.css',
})
export class MessagesComponent implements OnInit {
  readonly id = input<string>();
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly realtime = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly auth = inject(AuthService);
  private readonly scroller = viewChild<ElementRef<HTMLElement>>('scroller');

  protected readonly conversations = signal<Conversation[] | null>(null);
  protected readonly messages = signal<ChatMessage[]>([]);
  protected readonly error = signal<string | null>(null);
  protected readonly live = this.realtime.connected;
  protected readonly current = computed(() => this.conversations()?.find((c) => c.id === this.id()) ?? null);
  protected readonly draft = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(4000)] });

  constructor() {
    effect(() => {
      const id = this.id();
      this.messages.set([]);
      if (id) this.openConversation(id);
    });
  }

  ngOnInit(): void {
    this.loadConversations();
    this.realtime.messages$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((m) => {
      if (m.conversationId === this.id()) {
        if (!this.messages().some((x) => x.id === m.id)) this.messages.update((list) => [...list, m]);
        this.scrollToEnd();
        if (m.senderId !== this.auth.user()?.id) this.api.markRead(m.conversationId).subscribe();
      }
      this.loadConversations();
    });
  }

  private readonly dialog = inject(MatDialog);
  private readonly snack = inject(MatSnackBar);

  protected reportUser(c: Conversation): void {
    openReport(this.dialog, this.snack, { targetType: 'User', targetId: c.otherUserId, label: c.otherName });
  }
  protected reportMessage(m: ChatMessage): void {
    openReport(this.dialog, this.snack, { targetType: 'Message', targetId: m.id, label: 'this message' });
  }

  protected mine(m: ChatMessage): boolean { return m.senderId === this.auth.user()?.id; }
  protected back(): void { this.router.navigate(['/messages']); }

  protected send(): void {
    const id = this.id();
    const body = this.draft.value.trim();
    if (!id || !body) return;
    this.draft.disable();
    this.api.sendMessage(id, body).subscribe({
      next: (m) => {
        if (!this.messages().some((x) => x.id === m.id)) this.messages.update((list) => [...list, m]);
        this.draft.reset('');
        this.draft.enable();
        this.scrollToEnd();
      },
      error: (e) => { this.error.set(problemMessage(e)); this.draft.enable(); },
    });
  }

  private openConversation(id: string): void {
    this.api.messages(id).subscribe({
      next: (m) => {
        this.messages.set(m);
        this.scrollToEnd();
        this.api.markRead(id).subscribe(() => this.loadConversations());
      },
      error: (e) => this.error.set(problemMessage(e)),
    });
  }

  private loadConversations(): void {
    this.api.conversations().subscribe((c) => this.conversations.set(c));
  }

  private scrollToEnd(): void {
    setTimeout(() => {
      const el = this.scroller()?.nativeElement;
      if (el) el.scrollTop = el.scrollHeight;
    });
  }
}
