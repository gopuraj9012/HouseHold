import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatButtonToggleModule } from '@angular/material/button-toggle';
import { MatCardModule } from '@angular/material/card';
import { ApiService } from '../../core/api.service';
import { Provider } from '../../core/models';

@Component({
  selector: 'app-admin-providers',
  imports: [RouterLink, MatButtonModule, MatButtonToggleModule, MatCardModule],
  template: `
    <mat-button-toggle-group [value]="status()" (change)="status.set($event.value); load()" aria-label="Approval status" class="spaced">
      <mat-button-toggle value="Pending">Waiting</mat-button-toggle>
      <mat-button-toggle value="Approved">Approved</mat-button-toggle>
      <mat-button-toggle value="Rejected">Rejected</mat-button-toggle>
    </mat-button-toggle-group>
    <div class="card-list">
      @for (p of providers(); track p.id) {
        <mat-card appearance="outlined">
          <mat-card-content>
            <div class="row-between">
              <strong>
                @if (p.approvalStatus === 'Approved') { <a [routerLink]="['/providers', p.id]">{{ p.fullName }}</a> } @else { {{ p.fullName }} }
              </strong>
              @if (p.isPremium) { <span class="badge premium">Premium</span> }
            </div>
            <div class="muted">
              {{ p.categories.length ? names(p) : 'No services chosen yet' }}
              · {{ p.yearsOfExperience }} yrs · {{ p.latitude !== null ? 'location set' : 'no location' }}
              @if (p.reviewCount) { · ★ {{ p.avgRating.toFixed(1) }} ({{ p.reviewCount }}) }
            </div>
            @if (p.bio) { <p>{{ p.bio }}</p> }
            <div class="actions">
              @if (p.approvalStatus !== 'Approved') { <button mat-flat-button (click)="decide(p, true)">Approve</button> }
              @if (p.approvalStatus !== 'Rejected') { <button mat-stroked-button (click)="decide(p, false)">{{ p.approvalStatus === 'Approved' ? 'Revoke approval' : 'Reject' }}</button> }
            </div>
          </mat-card-content>
        </mat-card>
      } @empty { <p class="muted">{{ status() === 'Pending' ? 'Nobody is waiting. Nice.' : 'No providers here.' }}</p> }
    </div>
  `,
})
export class AdminProvidersComponent implements OnInit {
  private readonly api = inject(ApiService);
  protected readonly status = signal('Pending');
  protected readonly providers = signal<Provider[]>([]);
  ngOnInit(): void { this.load(); }
  protected names(p: Provider): string { return p.categories.map((c) => c.name).join(', '); }
  protected decide(p: Provider, approve: boolean): void {
    (approve ? this.api.approveProvider(p.id) : this.api.rejectProvider(p.id)).subscribe(() => this.load());
  }
  protected load(): void { this.api.adminProviders(this.status()).subscribe((p) => this.providers.set(p)); }
}
