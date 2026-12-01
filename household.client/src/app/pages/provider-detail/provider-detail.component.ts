import { AvatarComponent } from '../../shared/avatar.component';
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
  imports: [RouterLink, DatePipe, MatButtonModule, MatCardModule, MatChipsModule, MatIconModule, AvatarComponent],
  styles: `
    .profile-head { display: flex; gap: 20px; align-items: flex-start; flex-wrap: wrap; background: #fff; border: 1px solid var(--line); border-radius: 24px; padding: 24px; box-shadow: var(--shadow-sm); }
    .profile-head.is-premium { border-color: #fde68a; background: linear-gradient(135deg, #fffbeb, #fff 50%); }
    .profile-head .page-title { margin-bottom: 8px; display: flex; align-items: center; gap: 10px; flex-wrap: wrap; }
    .head-actions { display: flex; flex-direction: column; gap: 6px; align-items: stretch; }
    .about { line-height: 1.65; color: var(--ink-2); max-width: 760px; }
    .stars-text { color: var(--accent); letter-spacing: 2px; font-size: 1.05rem; }
    .stars-text .off { color: #e2e8f0; }
    @media (max-width: 599px) { .head-actions { flex-direction: row; width: 100%; } .profile-head { padding: 18px; } }
  `,
  template: `
    @if (notFound()) {
      <p>This provider isn't available.</p>
    } @else if (provider(); as p) {
      <section class="profile-head" [class.is-premium]="p.isPremium">
        <app-avatar [name]="p.fullName" size="lg" />
        <div class="grow">
          <h1 class="page-title">{{ p.fullName }} @if (p.isPremium) { <span class="badge premium">Premium</span> }</h1>
          <div class="meta-line">
            <span class="rating"><mat-icon>star</mat-icon>{{ p.reviewCount ? p.avgRating.toFixed(1) + ' (' + p.reviewCount + ' reviews)' : 'No reviews yet' }}</span>
            <span><mat-icon>workspace_premium</mat-icon>{{ p.yearsOfExperience }} years experience</span>
            <span><mat-icon>near_me</mat-icon>Serves {{ p.serviceRadiusKm }} km</span>
            <span><mat-icon>verified</mat-icon>Verified</span>
          </div>
          <mat-chip-set class="chips">@for (c of p.categories; track c.id) { <mat-chip disabled>{{ c.name }}</mat-chip> }</mat-chip-set>
        </div>
        <div class="head-actions">
          @if (auth.user()?.role === 'Client' || !auth.isLoggedIn()) {
            <a mat-flat-button routerLink="/jobs/new">Get a quote</a>
          }
          @if (auth.isLoggedIn() && auth.user()?.id !== p.id) {
            <button mat-button class="report-btn" (click)="reportUser(p)"><mat-icon>flag</mat-icon> Report</button>
          }
        </div>
      </section>
      @if (p.bio) { <h2 class="section-title">About</h2><p class="about">{{ p.bio }}</p> }
      <h2 class="section-title">Reviews</h2>
      @for (r of reviews(); track r.id) {
        <mat-card appearance="outlined" class="spaced">
          <mat-card-content>
            <div class="row-between">
              <span class="stars-text">{{ '★'.repeat(r.rating) }}<span class="off">{{ '★'.repeat(5 - r.rating) }}</span></span>
              <span class="muted small">{{ r.createdAt | date }}</span>
            </div>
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
