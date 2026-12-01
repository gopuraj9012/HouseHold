import { Component, inject, input, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatSnackBar } from '@angular/material/snack-bar';
import { openReport } from '../../shared/report-dialog.component';
import { forkJoin } from 'rxjs';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { Provider, Review } from '../../core/models';

@Component({
  selector: 'app-provider-detail',
  imports: [RouterLink, DatePipe, MatButtonModule, MatCardModule, MatChipsModule, MatIconModule],
  template: `
    @if (notFound()) {
      <p>This provider isn't available.</p>
    } @else if (provider(); as p) {
      <div class="row-between">
        <h1 class="page-title">{{ p.fullName }} @if (p.isPremium) { <span class="badge premium">Premium</span> }</h1>
        @if (auth.isLoggedIn() && auth.user()?.id !== p.id) {
          <button mat-button class="report-btn" (click)="reportUser(p)"><mat-icon>flag</mat-icon> Report</button>
        }
      </div>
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
            <div class="row-between">
              <span class="muted">{{ r.clientName }}</span>
              @if (auth.isLoggedIn()) {
                <button mat-button class="report-btn" (click)="reportReview(r)" aria-label="Report this review"><mat-icon>flag</mat-icon></button>
              }
            </div>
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
  private readonly dialog = inject(MatDialog);
  private readonly snack = inject(MatSnackBar);

  protected reportUser(p: Provider): void {
    openReport(this.dialog, this.snack, { targetType: 'User', targetId: p.id, label: p.fullName });
  }
  protected reportReview(r: Review): void {
    openReport(this.dialog, this.snack, { targetType: 'Review', targetId: r.id, label: 'this review' });
  }

  ngOnInit(): void {
    forkJoin([this.api.provider(this.id()), this.api.providerReviews(this.id())]).subscribe({
      next: ([p, r]) => { this.provider.set(p); this.reviews.set(r); },
      error: () => this.notFound.set(true),
    });
  }
}
