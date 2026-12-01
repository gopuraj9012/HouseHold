import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ApiService } from '../../core/api.service';
import { CategoriesService } from '../../core/categories.service';
import { currentPosition } from '../../core/geo';
import { problemMessage } from '../../core/errors';

@Component({
  selector: 'app-post-job',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatIconModule, MatInputModule, MatSelectModule],
  templateUrl: './post-job.component.html',
})
export class PostJobComponent {
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  protected readonly categories = toSignal(inject(CategoriesService).list(), { initialValue: [] });
  protected readonly error = signal<string | null>(null);
  protected readonly busy = signal(false);
  protected readonly located = signal<{ lat: number; lng: number } | null>(null);
  protected readonly locating = signal(false);
  protected readonly form = inject(FormBuilder).group({
    categoryId: ['', Validators.required],
    title: ['', [Validators.required, Validators.maxLength(150)]],
    description: ['', [Validators.required, Validators.maxLength(4000)]],
    line1: ['', [Validators.required, Validators.maxLength(200)]],
    city: ['', [Validators.required, Validators.maxLength(100)]],
    postalCode: [''],
    preferredDate: [''],
    budgetMin: [null as number | null, Validators.min(0)],
    budgetMax: [null as number | null, Validators.min(0)],
  });

  protected async locate(): Promise<void> {
    this.locating.set(true);
    const pos = await currentPosition();
    this.locating.set(false);
    if (pos) this.located.set(pos);
    else this.error.set('Could not get your location. Providers will still see the job by category.');
  }

  submit(): void {
    if (this.form.invalid) return this.form.markAllAsTouched();
    const v = this.form.getRawValue();
    this.busy.set(true);
    this.error.set(null);
    this.api.createJob({
      categoryId: v.categoryId!, title: v.title!, description: v.description!,
      address: { line1: v.line1!, city: v.city!, postalCode: v.postalCode || null, latitude: this.located()?.lat, longitude: this.located()?.lng },
      preferredDate: v.preferredDate || null,
      budgetMin: v.budgetMin || null,
      budgetMax: v.budgetMax || null,
    }).subscribe({
      next: (job) => this.router.navigate(['/jobs', job.id]),
      error: (e) => { this.error.set(problemMessage(e)); this.busy.set(false); },
    });
  }
}
