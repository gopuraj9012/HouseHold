import { MatIconModule } from '@angular/material/icon';
import { Component, inject, OnInit, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { ApiService } from '../../core/api.service';
import { CategoriesService } from '../../core/categories.service';
import { problemMessage } from '../../core/errors';
import { Job } from '../../core/models';
import { JobCardComponent } from '../../shared/job-card.component';

@Component({
  selector: 'app-find-jobs',
  imports: [RouterLink, MatButtonModule, MatFormFieldModule, MatIconModule, MatSelectModule, JobCardComponent],
  template: `
    <div class="page-head">
      <div>
        <h1 class="page-title">Find jobs</h1>
        <p class="page-sub">Open jobs within your service area, nearest first.</p>
      </div>
    </div>
    <div class="toolbar-row">
      <mat-form-field class="grow" subscriptSizing="dynamic">
        <mat-label>Category</mat-label>
        <mat-select [value]="categoryId()" (selectionChange)="categoryId.set($event.value); load()">
          <mat-option value="">My categories</mat-option>
          @for (c of categories(); track c.id) { <mat-option [value]="c.id">{{ c.name }}</mat-option> }
        </mat-select>
      </mat-form-field>
    </div>
    @if (error()) {
      <p class="error">{{ error() }}</p>
      <a mat-stroked-button routerLink="/profile">Check my profile</a>
    } @else if (jobs() === null) { <p>Loading…</p> }
    @else {
      <div class="card-grid">
        @for (j of jobs(); track j.id) { <app-job-card [job]="j" /> }
      </div>
      @if (jobs()!.length === 0) {
        <div class="empty"><mat-icon>travel_explore</mat-icon><p>No open jobs right now. We'll show new ones here as clients post them.</p></div>
      }
    }
  `,
})
export class FindJobsComponent implements OnInit {
  private readonly api = inject(ApiService);
  protected readonly categories = toSignal(inject(CategoriesService).list(), { initialValue: [] });
  protected readonly categoryId = signal('');
  protected readonly jobs = signal<Job[] | null>(null);
  protected readonly error = signal<string | null>(null);

  ngOnInit(): void { this.load(); }

  load(): void {
    this.jobs.set(null);
    this.error.set(null);
    this.api.openJobs({ categoryId: this.categoryId() || null }).subscribe({
      next: (j) => this.jobs.set(j),
      error: (e) => this.error.set(problemMessage(e)),
    });
  }
}
