import { Component, inject, input, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatSnackBar } from '@angular/material/snack-bar';
import { switchMap } from 'rxjs';
import { ApiService } from '../../core/api.service';
import { problemMessage } from '../../core/errors';
import { Payment, PremiumInfo } from '../../core/models';
import { PaymentService } from '../../core/payment.service';
import { money } from '../../shared/format';

@Component({
  selector: 'app-premium',
  imports: [DatePipe, MatButtonModule, MatCardModule, MatIconModule],
  template: `
    <h1 class="page-title">HouseHold Premium</h1>
    @if (info(); as i) {
      <mat-card appearance="outlined" class="premium-hero">
        <mat-card-content>
          @if (i.isPremium) {
            <p class="success"><mat-icon inline>workspace_premium</mat-icon> You're Premium until {{ i.premiumUntil | date: 'mediumDate' }}.</p>
          } @else {
            <p>You're on the free plan: {{ i.freeQuotesPerMonth }} quotes a month.</p>
          }
          <ul class="perks">
            <li>Unlimited quotes every month</li>
            <li>Shown first when clients search for pros</li>
            <li>Premium badge on your profile and quotes</li>
          </ul>
          <p><strong class="price">{{ price(i) }}</strong> for {{ i.days }} days. No auto-renewal.</p>
          @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
          <button mat-flat-button (click)="buy()" [disabled]="busy()">
            {{ i.isPremium ? 'Add ' + i.days + ' more days' : 'Go Premium' }}
          </button>
        </mat-card-content>
      </mat-card>
    } @else { <p>Loading…</p> }

    <h2 class="section-title">Payments</h2>
    @if (history().length) {
      <div class="table-wrap">
        <table>
          <thead><tr><th>Date</th><th>For</th><th>Amount</th><th>Status</th></tr></thead>
          <tbody>
            @for (p of history(); track p.id) {
              <tr>
                <td class="nowrap">{{ p.createdAt | date: 'mediumDate' }}</td>
                <td>{{ p.purpose === 'Premium' ? 'Premium' : 'Job: ' + p.jobTitle }}</td>
                <td class="nowrap">{{ p.purpose === 'Job' ? fmt(p.providerShare, p.currency) + ' earned' : fmt(p.amount, p.currency) }}</td>
                <td [class]="'status-' + (p.status === 'Succeeded' ? 'completed' : 'pending')">{{ p.status === 'Succeeded' ? 'Paid' : p.status }}</td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    } @else { <p class="muted">No payments yet.</p> }
  `,
})
export class PremiumComponent implements OnInit {
  readonly paymentId = input<string>();
  readonly cancelled = input<string>();
  private readonly api = inject(ApiService);
  private readonly payments = inject(PaymentService);
  private readonly snack = inject(MatSnackBar);
  private readonly router = inject(Router);
  protected readonly info = signal<PremiumInfo | null>(null);
  protected readonly history = signal<Payment[]>([]);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.load();
    if (this.paymentId()) {
      this.busy.set(true);
      this.payments.confirm(this.paymentId()!).subscribe({
        next: () => this.done(),
        error: (e) => { this.busy.set(false); this.error.set(problemMessage(e, 'We could not confirm the payment yet.')); },
      });
    } else if (this.cancelled()) {
      this.error.set('Payment was cancelled. You can try again.');
    }
  }

  protected price(i: PremiumInfo): string { return money(i.price, i.currency); }
  protected fmt(a: number, c: string): string { return money(a, c); }

  protected buy(): void {
    this.busy.set(true);
    this.error.set(null);
    this.api.premiumCheckout().pipe(switchMap((c) => this.payments.pay(c))).subscribe({
      next: (o) => {
        if (o.kind === 'redirect') return;
        if (o.kind === 'paid') this.done();
        else this.busy.set(false);
      },
      error: (e) => { this.busy.set(false); this.error.set(problemMessage(e, 'Payment did not go through.')); },
    });
  }

  private done(): void {
    this.busy.set(false);
    this.snack.open('Welcome to Premium!', 'OK', { duration: 4000 });
    this.router.navigate(['/premium'], { replaceUrl: true });
    this.load();
  }

  private load(): void {
    this.api.premium().subscribe((i) => this.info.set(i));
    this.api.myPayments().subscribe((p) => this.history.set(p.filter((x) => x.status !== 'Pending')));
  }
}
