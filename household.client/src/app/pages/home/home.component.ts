import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { catchError, of } from 'rxjs';
import { CategoriesService, Category } from '../../core/categories.service';
import { AuthService } from '../../core/auth.service';
import { categoryStyle } from '../../shared/category-style';

@Component({
  selector: 'app-home',
  imports: [RouterLink, MatButtonModule, MatIconModule],
  templateUrl: './home.component.html',
  styleUrl: './home.component.css',
})
export class HomeComponent {
  protected readonly auth = inject(AuthService);
  protected readonly categories = toSignal(
    inject(CategoriesService).list().pipe(catchError(() => of(null as Category[] | null))),
  );
  protected readonly style = categoryStyle;

  protected readonly features = [
    { icon: 'verified_user', title: 'Verified pros', text: 'Every provider is reviewed by our team' },
    { icon: 'request_quote', title: 'Free quotes', text: 'Compare prices before you book' },
    { icon: 'forum', title: 'Chat in the app', text: 'Agree the details in one place' },
    { icon: 'shield', title: 'Secure payments', text: 'UPI, cards and more via Razorpay or Stripe' },
  ];

  protected readonly steps = [
    { icon: 'edit_note', title: 'Post your job', text: 'Describe what you need, where and when. It takes a minute.' },
    { icon: 'request_quote', title: 'Get quotes', text: 'Nearby pros send prices. Check their ratings and reviews.' },
    { icon: 'handshake', title: 'Book and chat', text: 'Accept the best quote and sort the details in chat.' },
    { icon: 'thumb_up', title: 'Pay and review', text: 'Pay securely in the app, then rate the work.' },
  ];
}
