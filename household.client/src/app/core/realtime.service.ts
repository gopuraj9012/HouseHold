import { Injectable, effect, inject, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder, LogLevel } from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { AuthService } from './auth.service';
import { ChatMessage } from './models';

/** One SignalR connection per signed-in user. Emits new chat messages and job changes. */
@Injectable({ providedIn: 'root' })
export class RealtimeService {
  private readonly auth = inject(AuthService);
  private connection: HubConnection | null = null;

  readonly messages$ = new Subject<ChatMessage>();
  readonly jobUpdated$ = new Subject<{ jobId: string }>();
  readonly connected = signal(false);

  constructor() {
    effect(() => {
      const user = this.auth.user();
      void this.stop();
      if (user) void this.start();
    });
  }

  private async start(): Promise<void> {
    const conn = new HubConnectionBuilder()
      .withUrl('/hubs/chat', { accessTokenFactory: () => this.auth.token ?? '' })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();
    conn.on('message', (m: ChatMessage) => this.messages$.next(m));
    conn.on('jobUpdated', (e: { jobId: string }) => this.jobUpdated$.next(e));
    conn.onreconnected(() => this.connected.set(true));
    conn.onclose(() => this.connected.set(false));
    this.connection = conn;
    try {
      await conn.start();
      this.connected.set(true);
    } catch {
      this.connected.set(false); // Chat still works by refreshing; live updates resume on reconnect.
    }
  }

  private async stop(): Promise<void> {
    const conn = this.connection;
    this.connection = null;
    this.connected.set(false);
    if (conn) await conn.stop().catch(() => undefined);
  }
}
