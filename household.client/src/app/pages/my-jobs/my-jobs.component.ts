import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { ApiService } from '../../core/api.service';
import { Job } from '../../core/models';
import { RealtimeService } from '../../core/realtime.service';
import { JobCardComponent } from '../../shared/job-card.component';

@Component({
  selector: 'app-my-jobs',
  imports: [RouterLink, MatButtonModule, MatIconModule, JobCardComponent],
  template: `
    <div class="page-head">
      <div>
        <h1 class="page-title">My jobs</h1>
        <p class="page-sub">Track quotes, bookings and payments for every job.</p>
      </div>
      <a mat-flat-button routerLink="/jobs/new"><mat-icon>add</mat-icon> Post a job</a>
    </div>
    @if (jobs() === null) { <p>Loading…</p> }
    @else {
      <div class="card-grid">
        @for (j of jobs(); track j.id) { <app-job-card [job]="j" [showQuotes]="true" /> }
      </div>
      @if (jobs()!.length === 0) {
        <div class="empty">
          <mat-icon>post_add</mat-icon>
          <p>You haven't posted a job yet. Tell us what you need and pros nearby will send quotes.</p>
          <a mat-flat-button routerLink="/jobs/new">Post your first job</a>
        </div>
      }
    }
  `,
})
export class MyJobsComponent implements OnInit {
  private readonly api = inject(ApiService);
  private readonly realtime = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly jobs = signal<Job[] | null>(null);

  ngOnInit(): void {
    this.load();
    this.realtime.jobUpdated$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.load());
  }

  private load(): void { this.api.myJobs().subscribe((j) => this.jobs.set(j)); }
}
