import { Component, inject, input, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import { forkJoin } from 'rxjs';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { Provider, Review } from '../../core/models';

@Component({
  selector: 'app-provider-detail',
  imports: [RouterLink, DatePipe, MatButtonModule, MatCardModule, MatChipsModule],
  template: `
    @if (notFound()) {
      <p>This provider isn't available.</p>
    } @else if (provider(); as p) {
      <h1 class="page-title">{{ p.fullName }}</h1>
      <p class="muted">
        ★ {{ p.reviewCount ? p.avgRating.toFixed(1) + ' from ' + p.reviewCount + ' reviews' : 'No reviews yet' }}
        · {{ p.yearsOfExperience }} years experience · serves {{ p.serviceRadiusKm }} km
      </p>
      <mat-chip-set>@for (c of p.categories; track c.id) { <mat-chip disabled>{{ c.name }}</mat-chip> }</mat-chip-set>
      @if (p.bio) { <p>{{ p.bio }}</p> }
      @if (auth.user()?.role === 'Client' || !auth.isLoggedIn()) {
        <a mat-flat-button routerLink="/jobs/new">Post a job to get a quote</a>
      }
      <h2 class="section-title">Reviews</h2>
      @for (r of reviews(); track r.id) {
        <mat-card appearance="outlined" class="spaced">
          <mat-card-content>
            <div class="row-between"><strong>{{ '★'.repeat(r.rating) }}</strong><span class="muted">{{ r.createdAt | date }}</span></div>
            @if (r.comment) { <p>{{ r.comment }}</p> }
            <div class="muted">{{ r.clientName }}</div>
          </mat-card-content>
        </mat-card>
      } @empty { <p class="muted">No reviews yet.</p> }
    } @else { <p>Loading…</p> }
  `,
})
export class ProviderDetailComponent implements OnInit {
  readonly id = input.required<string>();
  private readonly api = inject(ApiService);
  protected readonly auth = inject(AuthService);
  protected readonly provider = signal<Provider | null>(null);
  protected readonly reviews = signal<Review[]>([]);
  protected readonly notFound = signal(false);

  ngOnInit(): void {
    forkJoin([this.api.provider(this.id()), this.api.providerReviews(this.id())]).subscribe({
      next: ([p, r]) => { this.provider.set(p); this.reviews.set(r); },
      error: () => this.notFound.set(true),
    });
  }
}
