import { Injectable, inject } from '@angular/core';
import { Observable, from, switchMap } from 'rxjs';
import { ApiService } from './api.service';
import { Checkout, Payment } from './models';

/** What happened after the user went through checkout. "redirect" means the browser is leaving for Stripe. */
export type PayOutcome = { kind: 'paid'; payment: Payment } | { kind: 'redirect' } | { kind: 'dismissed' };

interface RazorpayResponse { razorpay_payment_id: string; razorpay_order_id: string; razorpay_signature: string; }
declare global { interface Window { Razorpay?: new (options: object) => { open(): void }; } }

/**
 * Runs a checkout that the server started. Razorpay opens its own popup on this page, Stripe sends the browser
 * to its hosted page and back, and the simulated gateway (development only) is confirmed straight away.
 * Every path ends with the server verifying the payment with the gateway.
 */
@Injectable({ providedIn: 'root' })
export class PaymentService {
  private readonly api = inject(ApiService);
  private razorpayScript?: Promise<void>;

  pay(checkout: Checkout): Observable<PayOutcome> {
    switch (checkout.gateway) {
      case 'Stripe':
        window.location.assign(checkout.redirectUrl!);
        return from(Promise.resolve({ kind: 'redirect' } as PayOutcome));
      case 'Razorpay':
        return from(this.loadRazorpay()).pipe(switchMap(() => this.openRazorpay(checkout)));
      default:
        return this.confirm(checkout.paymentId);
    }
  }

  /** Asks the server to check a payment with the gateway, e.g. when Stripe sends the user back. */
  confirm(paymentId: string, body = {}): Observable<PayOutcome> {
    return new Observable<PayOutcome>((sub) =>
      this.api.confirmPayment(paymentId, body).subscribe({
        next: (payment) => { sub.next({ kind: 'paid', payment }); sub.complete(); },
        error: (e) => sub.error(e),
      }),
    );
  }

  private openRazorpay(c: Checkout): Observable<PayOutcome> {
    const r = c.razorpay!;
    return new Observable<PayOutcome>((sub) => {
      const rzp = new window.Razorpay!({
        key: r.keyId,
        order_id: r.orderId,
        amount: r.amount,
        currency: r.currency,
        name: 'HouseHold',
        description: c.description,
        prefill: { name: r.name, email: r.email },
        theme: { color: '#005cbb' },
        handler: (res: RazorpayResponse) =>
          this.confirm(c.paymentId, {
            razorpayPaymentId: res.razorpay_payment_id,
            razorpayOrderId: res.razorpay_order_id,
            razorpaySignature: res.razorpay_signature,
          }).subscribe(sub),
        modal: { ondismiss: () => { sub.next({ kind: 'dismissed' }); sub.complete(); } },
      });
      rzp.open();
    });
  }

  private loadRazorpay(): Promise<void> {
    if (window.Razorpay) return Promise.resolve();
    this.razorpayScript ??= new Promise<void>((resolve, reject) => {
      const s = document.createElement('script');
      s.src = 'https://checkout.razorpay.com/v1/checkout.js';
      s.onload = () => resolve();
      s.onerror = () => { this.razorpayScript = undefined; reject(new Error('Could not load Razorpay.')); };
      document.body.appendChild(s);
    });
    return this.razorpayScript;
  }
}
