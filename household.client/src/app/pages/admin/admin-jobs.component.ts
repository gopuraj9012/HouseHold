import { Component, inject, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { ApiService } from '../../core/api.service';
import { problemMessage } from '../../core/errors';
import { AdminJob } from '../../core/models';
import { STATUS_LABEL, money } from '../../shared/format';

@Component({
  selector: 'app-admin-jobs',
  imports: [DatePipe, RouterLink, MatButtonModule, MatButtonToggleModule],
  template: `
    <mat-button-toggle-group [value]="status()" (change)="status.set($event.value); load()" aria-label="Job status" class="spaced">
      <mat-button-toggle value="">All</mat-button-toggle>
      <mat-button-toggle value="Open">Open</mat-button-toggle>
      <mat-button-toggle value="Booked">Booked</mat-button-toggle>
      <mat-button-toggle value="Completed">Completed</mat-button-toggle>
      <mat-button-toggle value="Cancelled">Cancelled</mat-button-toggle>
    </mat-button-toggle-group>
    @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
    <div class="table-wrap">
      <table>
        <thead><tr><th>Job</th><th>Client</th><th>Provider</th><th>Quotes</th><th>Posted</th><th>Status</th><th></th></tr></thead>
        <tbody>
          @for (j of jobs(); track j.id) {
            <tr>
              <td><a [routerLink]="['/jobs', j.id]">{{ j.title }}</a><div class="muted small">{{ j.categoryName }} · {{ j.city }}</div></td>
              <td>{{ j.clientName }}</td>
              <td>{{ j.providerName ?? '—' }}</td>
              <td>{{ j.quoteCount }}</td>
              <td class="nowrap">{{ j.createdAt | date: 'mediumDate' }}</td>
              <td>{{ label[j.status] }} @if (j.isPaid) { <span class="badge paid">Paid</span> }</td>
              <td class="nowrap">
                @if (!j.isPaid && j.status !== 'Completed' && j.status !== 'Cancelled') {
                  @if (confirming() === j.id) {
                    <button mat-flat-button class="danger" (click)="cancel(j)">Confirm take down</button>
                    <button mat-button (click)="confirming.set(null)">Keep</button>
                  } @else {
                    <button mat-stroked-button (click)="confirming.set(j.id)">Take down</button>
                  }
                }
              </td>
            </tr>
          } @empty { <tr><td colspan="7" class="muted">No jobs.</td></tr> }
        </tbody>
      </table>
    </div>
  `,
  styles: `.danger { background: #b3261e; color: #fff; }`,
})
export class AdminJobsComponent implements OnInit {
  private readonly api = inject(ApiService);
  protected readonly jobs = signal<AdminJob[]>([]);
  protected readonly status = signal('');
  protected readonly confirming = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly label = STATUS_LABEL;
  ngOnInit(): void { this.load(); }
  protected fmt(a: number | null, c: string): string { return money(a, c); }
  protected cancel(j: AdminJob): void {
    this.confirming.set(null);
    this.api.adminCancelJob(j.id).subscribe({ next: () => this.load(), error: (e) => this.error.set(problemMessage(e)) });
  }
  protected load(): void { this.api.adminJobs({ status: this.status() }).subscribe((j) => this.jobs.set(j)); }
}
