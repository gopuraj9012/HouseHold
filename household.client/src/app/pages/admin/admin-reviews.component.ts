import { Component, inject, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatCardModule } from '@angular/material/card';
import { ApiService } from '../../core/api.service';
import { AdminReview } from '../../core/models';

@Component({
  selector: 'app-admin-reviews',
  imports: [DatePipe, RouterLink, MatButtonModule, MatButtonToggleModule, MatCardModule],
  template: `
    <mat-button-toggle-group [value]="filter()" (change)="filter.set($event.value); load()" aria-label="Review visibility" class="spaced">
      <mat-button-toggle value="all">All</mat-button-toggle>
      <mat-button-toggle value="visible">Visible</mat-button-toggle>
      <mat-button-toggle value="hidden">Hidden</mat-button-toggle>
    </mat-button-toggle-group>
    <p class="muted small">Hidden reviews disappear from the provider's profile and stop counting toward their rating.</p>
    <div class="card-list">
      @for (r of reviews(); track r.id) {
        <mat-card appearance="outlined" [class.hidden-review]="r.isHidden">
          <mat-card-content>
            <div class="row-between">
              <strong>{{ '★'.repeat(r.rating) }}{{ '☆'.repeat(5 - r.rating) }}</strong>
              <span class="muted small">{{ r.createdAt | date: 'mediumDate' }}</span>
            </div>
            @if (r.comment) { <p>{{ r.comment }}</p> }
            <div class="muted small">
              {{ r.clientName }} about <a [routerLink]="['/providers', r.providerId]">{{ r.providerName }}</a>
              · <a [routerLink]="['/jobs', r.jobId]">{{ r.jobTitle }}</a>
              @if (r.isHidden) { · <strong>Hidden</strong> }
            </div>
            <div class="actions">
              <button mat-stroked-button (click)="toggle(r)">{{ r.isHidden ? 'Show again' : 'Hide review' }}</button>
            </div>
          </mat-card-content>
        </mat-card>
      } @empty { <p class="muted">No reviews.</p> }
    </div>
  `,
  styles: `.hidden-review { opacity: 0.7; }`,
})
export class AdminReviewsComponent implements OnInit {
  private readonly api = inject(ApiService);
  protected readonly reviews = signal<AdminReview[]>([]);
  protected readonly filter = signal<'all' | 'visible' | 'hidden'>('all');
  ngOnInit(): void { this.load(); }
  protected toggle(r: AdminReview): void { this.api.setReviewHidden(r.id, !r.isHidden).subscribe(() => this.load()); }
  protected load(): void {
    const f = this.filter();
    this.api.adminReviews(f === 'all' ? null : f === 'hidden').subscribe((r) => this.reviews.set(r));
  }
}
