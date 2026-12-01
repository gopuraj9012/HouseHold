import { Component, computed, input } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { Job } from '../core/models';
import { categoryStyle } from './category-style';
import { STATUS_LABEL, budget } from './format';

@Component({
  selector: 'app-job-card',
  imports: [RouterLink, DatePipe, MatCardModule, MatIconModule],
  template: `
    @let j = job();
    <mat-card appearance="outlined" class="clickable job" [routerLink]="['/jobs', j.id]">
      <mat-card-content class="job-body">
        <span class="cat-chip" [style.background]="cat().bg" [style.color]="cat().color"><mat-icon>{{ cat().icon }}</mat-icon></span>
        <div class="job-main">
          <div class="row-between top">
            <strong class="title">{{ j.title }}</strong>
            <span class="badges">
              @if (j.paidAt) { <span class="badge paid">Paid</span> }
              <span class="badge" [class]="'badge status-' + j.status.toLowerCase()">{{ label[j.status] }}</span>
            </span>
          </div>
          <div class="meta-line">
            <span><mat-icon>sell</mat-icon>{{ j.categoryName }}</span>
            <span><mat-icon>place</mat-icon>{{ j.city }}@if (j.distanceKm !== null) { · {{ j.distanceKm }} km }</span>
            @if (j.preferredDate) { <span><mat-icon>event</mat-icon>{{ j.preferredDate | date: 'EEE, d MMM' }}</span> }
          </div>
          <div class="row-between foot">
            <span class="budget">{{ budgetText(j) }}</span>
            @if (showQuotes()) {
              <span class="pill" [class.hot]="j.quoteCount > 0"><mat-icon>request_quote</mat-icon>{{ j.quoteCount }} {{ j.quoteCount === 1 ? 'quote' : 'quotes' }}</span>
            }
            @if (j.myQuote) { <span class="pill">Your quote: {{ label[j.myQuote.status] }}</span> }
          </div>
        </div>
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .job-body { display: flex; gap: 14px; align-items: flex-start; }
    .job-main { flex: 1; min-width: 0; }
    .top { align-items: flex-start; flex-wrap: nowrap; }
    .title { font-size: 1.02rem; line-height: 1.35; }
    .badges { display: inline-flex; gap: 4px; flex: none; }
    .meta-line { margin-top: 6px; }
    .foot { margin-top: 12px; }
    .budget { font-weight: 700; color: var(--ink); }
    .pill { display: inline-flex; align-items: center; gap: 4px; font-size: 0.8rem; font-weight: 600; color: var(--muted); background: #f1f5f9; padding: 3px 10px; border-radius: 999px; }
    .pill.hot { color: var(--brand-800); background: var(--brand-50); }
    .pill .mat-icon { font-size: 16px; width: 16px; height: 16px; }
    @media (max-width: 480px) { .cat-chip { width: 40px; height: 40px; border-radius: 12px; } .top { flex-wrap: wrap; } }
  `,
})
export class JobCardComponent {
  readonly job = input.required<Job>();
  readonly showQuotes = input(false);
  protected readonly label = STATUS_LABEL;
  protected readonly cat = computed(() => categoryStyle(this.job().categoryName));
  protected budgetText(j: Job): string { return budget(j.budgetMin, j.budgetMax, j.currency); }
}
