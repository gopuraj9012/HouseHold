import { Component, inject, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { debounceTime } from 'rxjs';
import { ApiService } from '../../core/api.service';
import { problemMessage } from '../../core/errors';
import { AdminUser } from '../../core/models';

@Component({
  selector: 'app-admin-users',
  imports: [DatePipe, ReactiveFormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  template: `
    <div class="toolbar-row">
      <mat-form-field class="grow" subscriptSizing="dynamic">
        <mat-label>Search name or email</mat-label>
        <input matInput [formControl]="q" />
      </mat-form-field>
      <mat-form-field subscriptSizing="dynamic">
        <mat-label>Role</mat-label>
        <mat-select [value]="role()" (selectionChange)="role.set($event.value); load()">
          <mat-option value="">All</mat-option><mat-option value="Client">Clients</mat-option>
          <mat-option value="Provider">Providers</mat-option><mat-option value="Admin">Admins</mat-option>
        </mat-select>
      </mat-form-field>
      <mat-form-field subscriptSizing="dynamic">
        <mat-label>Status</mat-label>
        <mat-select [value]="status()" (selectionChange)="status.set($event.value); load()">
          <mat-option value="">All</mat-option><mat-option value="Active">Active</mat-option><mat-option value="Suspended">Suspended</mat-option>
        </mat-select>
      </mat-form-field>
    </div>
    @if (error()) { <p class="error" role="alert">{{ error() }}</p> }
    <div class="table-wrap">
      <table>
        <thead><tr><th>Name</th><th>Email</th><th>Role</th><th>Country</th><th>Joined</th><th>Status</th><th></th></tr></thead>
        <tbody>
          @for (u of users(); track u.id) {
            <tr>
              <td>{{ u.fullName }} @if (u.isPremium) { <span class="badge premium">Premium</span> }</td>
              <td>{{ u.email }}</td>
              <td>{{ u.role }}@if (u.approvalStatus && u.approvalStatus !== 'Approved') { <span class="muted"> ({{ u.approvalStatus }})</span> }</td>
              <td>{{ u.countryCode }}</td>
              <td class="nowrap">{{ u.createdAt | date: 'mediumDate' }}</td>
              <td [class]="u.status === 'Suspended' ? 'error' : ''">{{ u.status }}</td>
              <td class="nowrap">
                @if (u.role !== 'Admin') {
                  <button mat-stroked-button (click)="toggle(u)">{{ u.status === 'Suspended' ? 'Restore' : 'Suspend' }}</button>
                }
              </td>
            </tr>
          } @empty { <tr><td colspan="7" class="muted">No users match.</td></tr> }
        </tbody>
      </table>
    </div>
  `,
})
export class AdminUsersComponent implements OnInit {
  private readonly api = inject(ApiService);
  protected readonly users = signal<AdminUser[]>([]);
  protected readonly role = signal('');
  protected readonly status = signal('');
  protected readonly error = signal<string | null>(null);
  protected readonly q = new FormControl('', { nonNullable: true });

  ngOnInit(): void {
    this.load();
    this.q.valueChanges.pipe(debounceTime(300)).subscribe(() => this.load());
  }

  protected toggle(u: AdminUser): void {
    this.error.set(null);
    this.api.suspendUser(u.id, u.status !== 'Suspended').subscribe({
      next: () => this.load(),
      error: (e) => this.error.set(problemMessage(e)),
    });
  }

  protected load(): void {
    this.api.adminUsers({ q: this.q.value, role: this.role(), status: this.status() }).subscribe((u) => this.users.set(u));
  }
}
