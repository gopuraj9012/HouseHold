import { Component, inject, OnInit, output, signal } from '@angular/core';
import { ApiService } from '../../core/api.service';
import { AdminStats } from '../../core/models';
import { money } from '../../shared/format';

@Component({
  selector: 'app-admin-overview',
  template: `
    @if (stats(); as s) {
      <div class="stat-grid">
        <button class="stat clickable" [class.alert]="s.pendingProviders > 0" (click)="open.emit('providers')">
          <div class="num">{{ s.pendingProviders }}</div><div class="lbl">Providers to approve</div>
        </button>
        <button class="stat clickable" [class.alert]="s.openReports > 0" (click)="open.emit('reports')">
          <div class="num">{{ s.openReports }}</div><div class="lbl">Open reports</div>
        </button>
        <div class="stat"><div class="num">{{ s.clients }}</div><div class="lbl">Clients</div></div>
        <div class="stat"><div class="num">{{ s.providers }}</div><div class="lbl">Providers ({{ s.premiumProviders }} Premium)</div></div>
        <div class="stat"><div class="num">{{ s.suspendedUsers }}</div><div class="lbl">Suspended</div></div>
        <div class="stat"><div class="num">{{ s.openJobs }}</div><div class="lbl">Open jobs</div></div>
        <div class="stat"><div class="num">{{ s.bookedJobs }}</div><div class="lbl">Booked jobs</div></div>
        <div class="stat"><div class="num">{{ s.completedJobs }}</div><div class="lbl">Completed jobs</div></div>
        @for (r of s.revenue; track r.currency) {
          <div class="stat"><div class="num">{{ fmt(r.commission, r.currency) }}</div><div class="lbl">Earnings in {{ r.currency }} (of {{ fmt(r.gross, r.currency) }} paid)</div></div>
        } @empty {
          <div class="stat"><div class="num">0</div><div class="lbl">Earnings (no payments yet)</div></div>
        }
      </div>
    } @else { <p>Loading…</p> }
  `,
  styles: `button.stat { text-align: left; font: inherit; color: inherit; cursor: pointer; }`,
})
export class AdminOverviewComponent implements OnInit {
  readonly open = output<string>();
  private readonly api = inject(ApiService);
  protected readonly stats = signal<AdminStats | null>(null);
  ngOnInit(): void { this.api.adminStats().subscribe((s) => this.stats.set(s)); }
  protected fmt(a: number, c: string): string { return money(a, c); }
}
