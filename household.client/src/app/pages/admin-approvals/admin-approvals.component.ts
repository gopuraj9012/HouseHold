import { Component, inject, OnInit, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { ApiService } from '../../core/api.service';
import { Provider } from '../../core/models';

@Component({
  selector: 'app-admin-approvals',
  imports: [MatButtonModule, MatCardModule],
  template: `
    <h1 class="page-title">Providers waiting for approval</h1>
    <div class="card-list">
      @for (p of pending(); track p.id) {
        <mat-card appearance="outlined">
          <mat-card-content>
            <strong>{{ p.fullName }}</strong>
            <div class="muted">
              {{ p.categories.length ? p.categories.map(c => c.name).join(', ') : 'No services chosen yet' }}
              · {{ p.yearsOfExperience }} yrs · {{ p.latitude !== null ? 'location set' : 'no location' }}
            </div>
            @if (p.bio) { <p>{{ p.bio }}</p> }
            <div class="actions">
              <button mat-flat-button (click)="decide(p, true)">Approve</button>
              <button mat-stroked-button (click)="decide(p, false)">Reject</button>
            </div>
          </mat-card-content>
        </mat-card>
      } @empty { <p class="muted">Nobody is waiting. Nice.</p> }
    </div>
  `,
})
export class AdminApprovalsComponent implements OnInit {
  private readonly api = inject(ApiService);
  protected readonly pending = signal<Provider[]>([]);

  ngOnInit(): void { this.load(); }

  protected decide(p: Provider, approve: boolean): void {
    (approve ? this.api.approveProvider(p.id) : this.api.rejectProvider(p.id)).subscribe(() => this.load());
  }

  private load(): void { this.api.pendingProviders().subscribe((p) => this.pending.set(p)); }
}
