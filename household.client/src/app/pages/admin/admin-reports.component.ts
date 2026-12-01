import { Component, inject, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { ApiService } from '../../core/api.service';
import { AdminReport } from '../../core/models';

@Component({
  selector: 'app-admin-reports',
  imports: [DatePipe, RouterLink, FormsModule, MatButtonModule, MatButtonToggleModule, MatCardModule, MatFormFieldModule, MatInputModule],
  template: `
    <mat-button-toggle-group [value]="status()" (change)="status.set($event.value); load()" aria-label="Report status" class="spaced">
      <mat-button-toggle value="Open">Open</mat-button-toggle>
      <mat-button-toggle value="Resolved">Resolved</mat-button-toggle>
      <mat-button-toggle value="Dismissed">Dismissed</mat-button-toggle>
    </mat-button-toggle-group>
    <div class="card-list">
      @for (r of reports(); track r.id) {
        <mat-card appearance="outlined">
          <mat-card-content>
            <div class="row-between">
              <strong>
                @switch (r.targetType) {
                  @case ('Job') { <a [routerLink]="['/jobs', r.targetId]">{{ r.targetSummary }}</a> }
                  @default { {{ r.targetSummary }} }
                }
              </strong>
              <span class="muted small">{{ r.createdAt | date: 'medium' }}</span>
            </div>
            <p class="pre">{{ r.reason }}</p>
            <div class="muted small">Reported by {{ r.reporterName }}</div>
            @if (r.status === 'Open') {
              <mat-form-field class="full-width top-gap" subscriptSizing="dynamic">
                <mat-label>Note (optional)</mat-label>
                <input matInput [(ngModel)]="notes[r.id]" />
              </mat-form-field>
              <div class="actions">
                <button mat-flat-button (click)="close(r, 'resolve')">Mark resolved</button>
                <button mat-stroked-button (click)="close(r, 'dismiss')">Dismiss</button>
              </div>
              <p class="muted small">To act on it, use the Users, Jobs or Reviews tab (suspend, take down or hide).</p>
            } @else {
              <p class="muted small">{{ r.status }} {{ r.resolvedAt | date: 'medium' }}@if (r.adminNote) { · {{ r.adminNote }} }</p>
            }
          </mat-card-content>
        </mat-card>
      } @empty { <p class="muted">{{ status() === 'Open' ? 'No open reports.' : 'Nothing here.' }}</p> }
    </div>
  `,
})
export class AdminReportsComponent implements OnInit {
  private readonly api = inject(ApiService);
  protected readonly reports = signal<AdminReport[]>([]);
  protected readonly status = signal('Open');
  protected notes: Record<string, string> = {};
  ngOnInit(): void { this.load(); }
  protected close(r: AdminReport, action: 'resolve' | 'dismiss'): void {
    this.api.closeReport(r.id, action, this.notes[r.id]?.trim() || null).subscribe(() => this.load());
  }
  protected load(): void { this.api.adminReports(this.status()).subscribe((r) => this.reports.set(r)); }
}
