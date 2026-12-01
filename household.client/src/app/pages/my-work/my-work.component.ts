import { Component, inject, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatTabsModule } from '@angular/material/tabs';
import { forkJoin } from 'rxjs';
import { ApiService } from '../../core/api.service';
import { Job, Quote } from '../../core/models';
import { JobCardComponent } from '../../shared/job-card.component';
import { STATUS_LABEL, money } from '../../shared/format';

@Component({
  selector: 'app-my-work',
  imports: [RouterLink, DatePipe, MatCardModule, MatTabsModule, JobCardComponent],
  template: `
    <h1 class="page-title">My work</h1>
    <mat-tab-group mat-stretch-tabs="false">
      <mat-tab label="Booked jobs">
        <div class="card-list tab-body">
          @for (j of jobs(); track j.id) { <app-job-card [job]="j" /> }
          @empty { <p class="muted">No booked jobs yet. Send quotes from Find jobs.</p> }
        </div>
      </mat-tab>
      <mat-tab label="My quotes">
        <div class="card-list tab-body">
          @for (q of quotes(); track q.id) {
            <mat-card appearance="outlined" class="clickable" [routerLink]="['/jobs', q.jobId]">
              <mat-card-content>
                <div class="row-between">
                  <strong>{{ q.jobTitle }}</strong>
                  <span class="badge" [class]="'status-' + q.status.toLowerCase()">{{ label[q.status] }}</span>
                </div>
                <div class="muted">{{ price(q) }} · sent {{ q.createdAt | date: 'mediumDate' }}</div>
              </mat-card-content>
            </mat-card>
          } @empty { <p class="muted">You haven't sent any quotes yet.</p> }
        </div>
      </mat-tab>
    </mat-tab-group>
  `,
})
export class MyWorkComponent implements OnInit {
  private readonly api = inject(ApiService);
  protected readonly jobs = signal<Job[]>([]);
  protected readonly quotes = signal<Quote[]>([]);
  protected readonly label = STATUS_LABEL;

  ngOnInit(): void {
    forkJoin([this.api.assignedJobs(), this.api.myQuotes()]).subscribe(([j, q]) => { this.jobs.set(j); this.quotes.set(q); });
  }

  protected price(q: Quote): string { return money(q.price, q.currency); }
}
