import { Component, input } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { Job } from '../core/models';
import { STATUS_LABEL, budget } from './format';

@Component({
  selector: 'app-job-card',
  imports: [RouterLink, DatePipe, MatCardModule],
  template: `
    @let j = job();
    <mat-card appearance="outlined" class="clickable" [routerLink]="['/jobs', j.id]">
      <mat-card-content>
        <div class="row-between">
          <strong>{{ j.title }}</strong>
          <span class="badge" [class]="'status-' + j.status.toLowerCase()">{{ label[j.status] }}</span>
        </div>
        <div class="muted">
          {{ j.categoryName }} · {{ j.city }}
          @if (j.distanceKm !== null) { · {{ j.distanceKm }} km }
          @if (j.preferredDate) { · {{ j.preferredDate | date: 'mediumDate' }} }
        </div>
        <div class="row-between meta">
          <span>{{ budgetText(j) }}</span>
          @if (showQuotes()) { <span class="muted">{{ j.quoteCount }} {{ j.quoteCount === 1 ? 'quote' : 'quotes' }}</span> }
          @if (j.myQuote) { <span class="muted">Your quote: {{ label[j.myQuote.status] }}</span> }
        </div>
      </mat-card-content>
    </mat-card>
  `,
})
export class JobCardComponent {
  readonly job = input.required<Job>();
  readonly showQuotes = input(false);
  protected readonly label = STATUS_LABEL;
  protected budgetText(j: Job): string { return budget(j.budgetMin, j.budgetMax, j.currency); }
}
