import { Component, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MAT_DIALOG_DATA, MatDialog, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ApiService } from '../core/api.service';
import { problemMessage } from '../core/errors';
import { ReportTarget } from '../core/models';

export interface ReportData { targetType: ReportTarget; targetId: string; label: string; }

/** Lets any user flag a person, job, review or message for an admin. */
@Component({
  selector: 'app-report-dialog',
  imports: [ReactiveFormsModule, MatDialogModule, MatButtonModule, MatFormFieldModule, MatInputModule],
  template: `
    <h2 mat-dialog-title>Report {{ data.label }}</h2>
    <mat-dialog-content>
      <p class="muted">Tell us what's wrong. An admin will review it. The other person isn't told who reported them.</p>
      <mat-form-field class="full-width">
        <mat-label>What happened?</mat-label>
        <textarea matInput [formControl]="reason" rows="4" cdkFocusInitial></textarea>
        <mat-error>Please write at least a few words.</mat-error>
      </mat-form-field>
      @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button mat-button mat-dialog-close>Cancel</button>
      <button mat-flat-button (click)="send()" [disabled]="busy()">Send report</button>
    </mat-dialog-actions>
  `,
})
export class ReportDialogComponent {
  protected readonly data = inject<ReportData>(MAT_DIALOG_DATA);
  private readonly ref = inject(MatDialogRef<ReportDialogComponent>);
  private readonly api = inject(ApiService);
  protected readonly reason = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.minLength(5), Validators.maxLength(1000)] });
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  protected send(): void {
    if (this.reason.invalid) return this.reason.markAsTouched();
    this.busy.set(true);
    this.api.report(this.data.targetType, this.data.targetId, this.reason.value.trim()).subscribe({
      next: () => this.ref.close(true),
      error: (e) => { this.busy.set(false); this.error.set(problemMessage(e)); },
    });
  }
}

/** Opens the report dialog and shows a short confirmation when it is sent. */
export function openReport(dialog: MatDialog, snack: MatSnackBar, data: ReportData): void {
  dialog.open(ReportDialogComponent, { data, width: '440px', maxWidth: '95vw' }).afterClosed().subscribe((sent) => {
    if (sent) snack.open('Thanks, your report was sent to our team.', 'OK', { duration: 4000 });
  });
}
