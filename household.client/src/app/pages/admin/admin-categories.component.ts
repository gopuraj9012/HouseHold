import { Component, inject, OnInit, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { ApiService } from '../../core/api.service';
import { problemMessage } from '../../core/errors';
import { AdminCategory } from '../../core/models';

@Component({
  selector: 'app-admin-categories',
  imports: [ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSlideToggleModule],
  template: `
    <form class="toolbar-row" (submit)="$event.preventDefault(); add()">
      <mat-form-field class="grow" subscriptSizing="dynamic">
        <mat-label>New category</mat-label>
        <input matInput [formControl]="name" placeholder="e.g. Pest control" />
      </mat-form-field>
      <button mat-flat-button type="submit" [disabled]="name.invalid">Add</button>
    </form>
    @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
    <div class="table-wrap">
      <table>
        <thead><tr><th>Name</th><th>Providers</th><th>Jobs</th><th>Shown to users</th></tr></thead>
        <tbody>
          @for (c of categories(); track c.id) {
            <tr>
              <td>
                @if (editing() === c.id) {
                  <input class="inline-edit" #n [value]="c.name" (keydown.enter)="rename(c, n.value)" (keydown.escape)="editing.set(null)" aria-label="Category name" />
                  <button mat-button (click)="rename(c, n.value)">Save</button>
                } @else {
                  {{ c.name }} <button mat-button (click)="editing.set(c.id)">Rename</button>
                }
              </td>
              <td>{{ c.providerCount }}</td>
              <td>{{ c.jobCount }}</td>
              <td><mat-slide-toggle [checked]="c.isActive" (change)="save(c, c.name, $event.checked)" [attr.aria-label]="'Show ' + c.name" /></td>
            </tr>
          }
        </tbody>
      </table>
    </div>
    <p class="muted small">Hidden categories stay on existing jobs but can't be chosen for new ones.</p>
  `,
  styles: `.inline-edit { font: inherit; padding: 4px 8px; border: 1px solid #c4c7c5; border-radius: 6px; }`,
})
export class AdminCategoriesComponent implements OnInit {
  private readonly api = inject(ApiService);
  protected readonly categories = signal<AdminCategory[]>([]);
  protected readonly editing = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly name = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(80)] });

  ngOnInit(): void { this.load(); }

  protected add(): void {
    if (this.name.invalid) return;
    this.error.set(null);
    this.api.createCategory(this.name.value.trim()).subscribe({
      next: () => { this.name.reset(); this.load(); },
      error: (e) => this.error.set(problemMessage(e)),
    });
  }

  protected rename(c: AdminCategory, name: string): void { this.save(c, name.trim(), c.isActive); }

  protected save(c: AdminCategory, name: string, isActive: boolean): void {
    this.error.set(null);
    this.api.updateCategory(c.id, name, isActive).subscribe({
      next: () => { this.editing.set(null); this.load(); },
      error: (e) => { this.error.set(problemMessage(e)); this.load(); },
    });
  }

  private load(): void { this.api.adminCategories().subscribe((c) => this.categories.set(c)); }
}
