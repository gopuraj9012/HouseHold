import { Component, inject, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { ApiService } from '../../core/api.service';
import { AdminPayment } from '../../core/models';
import { money } from '../../shared/format';

@Component({
  selector: 'app-admin-payments',
  imports: [DatePipe, MatButtonToggleModule],
  template: `
    <mat-button-toggle-group [value]="status()" (change)="status.set($event.value); load()" aria-label="Payment status" class="spaced">
      <mat-button-toggle value="Succeeded">Paid</mat-button-toggle>
      <mat-button-toggle value="Pending">Pending</mat-button-toggle>
      <mat-button-toggle value="Failed">Failed</mat-button-toggle>
      <mat-button-toggle value="">All</mat-button-toggle>
    </mat-button-toggle-group>
    <div class="table-wrap">
      <table>
        <thead><tr><th>Date</th><th>Payer</th><th>For</th><th>Gateway</th><th>Amount</th><th>Our share</th><th>Status</th></tr></thead>
        <tbody>
          @for (p of payments(); track p.id) {
            <tr>
              <td class="nowrap">{{ (p.paidAt ?? p.createdAt) | date: 'short' }}</td>
              <td>{{ p.payerName }}</td>
              <td>{{ p.purpose === 'Premium' ? 'Premium' : p.jobTitle }}</td>
              <td>{{ p.gateway === 'Simulated' ? 'Test (simulated)' : p.gateway }}</td>
              <td class="nowrap">{{ fmt(p.amount, p.currency) }}</td>
              <td class="nowrap">{{ fmt(p.commission, p.currency) }}</td>
              <td>{{ p.status === 'Succeeded' ? 'Paid' : p.status }}</td>
            </tr>
          } @empty { <tr><td colspan="7" class="muted">No payments.</td></tr> }
        </tbody>
      </table>
    </div>
  `,
})
export class AdminPaymentsComponent implements OnInit {
  private readonly api = inject(ApiService);
  protected readonly payments = signal<AdminPayment[]>([]);
  protected readonly status = signal('Succeeded');
  ngOnInit(): void { this.load(); }
  protected fmt(a: number, c: string): string { return money(a, c); }
  protected load(): void { this.api.adminPayments(this.status() || undefined).subscribe((p) => this.payments.set(p)); }
}
