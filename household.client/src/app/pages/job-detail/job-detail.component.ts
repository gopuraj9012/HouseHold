import { Component, DestroyRef, computed, inject, input, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { filter, switchMap } from 'rxjs';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { problemMessage } from '../../core/errors';
import { Job, Quote } from '../../core/models';
import { RealtimeService } from '../../core/realtime.service';
import { PaymentService } from '../../core/payment.service';
import { openReport } from '../../shared/report-dialog.component';
import { STATUS_LABEL, budget, money } from '../../shared/format';
import { AvatarComponent } from '../../shared/avatar.component';
import { categoryStyle } from '../../shared/category-style';

@Component({
  selector: 'app-job-detail',
  imports: [
    RouterLink, DatePipe, ReactiveFormsModule, AvatarComponent, MatButtonModule, MatCardModule, MatFormFieldModule, MatIconModule, MatInputModule,
  ],
  templateUrl: './job-detail.component.html',
  styles: `
    .job-head { background: #fff; border: 1px solid var(--line); border-radius: 24px; padding: 22px 24px; box-shadow: var(--shadow-sm); margin-bottom: 20px; }
    .job-head .top { margin-bottom: 14px; }
    .job-head .page-title { margin-bottom: 10px; }
    .badges { display: inline-flex; gap: 4px; }
    .desc { margin: 16px 0 0; line-height: 1.65; color: var(--ink-2); }
    .plain { color: inherit; text-decoration: none; }
    .quote-top { align-items: flex-start; }
    .price-col { display: flex; flex-direction: column; align-items: flex-end; gap: 6px; }
    .quote-msg { background: #f8fafc; border-radius: 12px; padding: 10px 14px; margin: 14px 0 0; color: var(--ink-2); font-style: italic; }
    @media (max-width: 599px) { .job-head { padding: 18px; } }
  `,
})
export class JobDetailComponent implements OnInit {
  readonly id = input.required<string>();
  /** Set when Stripe sends the user back after paying. */
  readonly paymentId = input<string>();
  readonly cancelled = input<string>();
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  private readonly realtime = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly fb = inject(FormBuilder);
  protected readonly auth = inject(AuthService);
  private readonly payments = inject(PaymentService);
  private readonly dialog = inject(MatDialog);
  private readonly snack = inject(MatSnackBar);

  protected readonly job = signal<Job | null>(null);
  protected readonly quotes = signal<Quote[]>([]);
  protected readonly notFound = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly label = STATUS_LABEL;

  protected readonly cat = computed(() => categoryStyle(this.job()?.categoryName));
  protected readonly isOwner = computed(() => this.job()?.clientId === this.auth.user()?.id);
  protected readonly isAssigned = computed(() => !!this.job() && this.job()!.assignedProviderId === this.auth.user()?.id);
  protected readonly isProvider = computed(() => this.auth.user()?.role === 'Provider');

  protected readonly quoteForm = this.fb.group({
    price: [null as number | null, [Validators.required, Validators.min(1)]],
    availableDate: [''],
    message: ['', Validators.maxLength(1000)],
  });
  protected readonly rating = signal(0);
  protected readonly reviewComment = this.fb.control('', Validators.maxLength(2000));

  protected readonly canPay = computed(() => {
    const j = this.job();
    return !!j && this.isOwner() && !j.paidAt && !!j.assignedProviderId && ['Booked', 'InProgress', 'Completed'].includes(j.status);
  });
  protected readonly acceptedQuote = computed(() => this.quotes().find((q) => q.status === 'Accepted') ?? null);

  ngOnInit(): void {
    this.load();
    if (this.paymentId()) this.finishRedirectPayment(this.paymentId()!);
    else if (this.cancelled()) this.error.set('Payment was cancelled. You can try again.');
    this.realtime.jobUpdated$
      .pipe(filter((e) => e.jobId === this.id()), takeUntilDestroyed(this.destroyRef))
      .subscribe(() => this.load());
  }

  protected budgetText(j: Job): string { return budget(j.budgetMin, j.budgetMax, j.currency); }
  protected price(q: Quote): string { return money(q.price, q.currency); }

  protected accept(q: Quote): void { this.run(this.api.acceptQuote(q.id)); }
  protected cancel(): void { this.run(this.api.cancelJob(this.id())); }
  protected complete(): void { this.run(this.api.completeJob(this.id())); }
  protected withdraw(q: Quote): void { this.run(this.api.withdrawQuote(q.id)); }

  protected sendQuote(): void {
    if (this.quoteForm.invalid) return this.quoteForm.markAllAsTouched();
    const v = this.quoteForm.getRawValue();
    this.run(this.api.sendQuote(this.id(), { price: v.price!, message: v.message || null, availableDate: v.availableDate || null }));
  }

  protected submitReview(): void {
    if (!this.rating()) { this.error.set('Choose a star rating.'); return; }
    this.run(this.api.review(this.id(), this.rating(), this.reviewComment.value || null));
  }

  protected pay(): void {
    this.busy.set(true);
    this.error.set(null);
    this.api.jobCheckout(this.id()).pipe(switchMap((c) => this.payments.pay(c))).subscribe({
      next: (o) => {
        if (o.kind === 'redirect') return; // leaving for Stripe
        this.busy.set(false);
        if (o.kind === 'paid') { this.snack.open('Payment received. Thank you!', 'OK', { duration: 4000 }); this.load(); }
      },
      error: (e) => { this.busy.set(false); this.error.set(problemMessage(e, 'Payment did not go through.')); },
    });
  }

  protected report(type: 'Job' | 'User', targetId: string, label: string): void {
    openReport(this.dialog, this.snack, { targetType: type, targetId, label });
  }

  private finishRedirectPayment(paymentId: string): void {
    this.busy.set(true);
    this.payments.confirm(paymentId).subscribe({
      next: () => {
        this.busy.set(false);
        this.snack.open('Payment received. Thank you!', 'OK', { duration: 4000 });
        this.router.navigate(['/jobs', this.id()], { replaceUrl: true });
        this.load();
      },
      error: (e) => { this.busy.set(false); this.error.set(problemMessage(e, 'We could not confirm the payment yet.')); },
    });
  }

  protected openChat(conversationId: string | null): void {
    if (conversationId) this.router.navigate(['/messages', conversationId]);
  }

  private run(obs: import('rxjs').Observable<unknown>): void {
    this.busy.set(true);
    this.error.set(null);
    obs.subscribe({
      next: () => { this.busy.set(false); this.load(); },
      error: (e) => { this.busy.set(false); this.error.set(problemMessage(e)); },
    });
  }

  private load(): void {
    this.api.job(this.id()).subscribe({
      next: (j) => {
        this.job.set(j);
        if (j.clientId === this.auth.user()?.id) this.api.jobQuotes(j.id).subscribe((q) => this.quotes.set(q));
      },
      error: () => this.notFound.set(true),
    });
  }
}
