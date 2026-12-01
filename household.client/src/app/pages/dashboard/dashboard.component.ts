import { Component, inject } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { AuthService } from '../../core/auth.service';

@Component({
  selector: 'app-dashboard',
  imports: [MatCardModule],
  template: `
    @if (auth.user(); as user) {
      <h1 class="page-title">Welcome, {{ user.fullName }}</h1>
      <mat-card appearance="outlined">
        <mat-card-content>
          @switch (user.role) {
            @case ('Provider') {
              <p>Your provider account is created. Next you'll add your services and service area, then an admin approves your profile before you can quote on jobs.</p>
            }
            @case ('Client') {
              <p>Your account is ready. Posting jobs and comparing quotes arrives in the next update.</p>
            }
            @default { <p>Admin tools arrive in a later update.</p> }
          }
        </mat-card-content>
      </mat-card>
    }
  `,
})
export class DashboardComponent {
  protected readonly auth = inject(AuthService);
}
