import { Component, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { Provider } from '../../core/models';

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink, MatButtonModule, MatCardModule, MatIconModule],
  template: `
    @if (auth.user(); as user) {
      <h1 class="page-title">Welcome, {{ user.fullName }}</h1>
      @switch (user.role) {
        @case ('Client') {
          <div class="tiles">
            <a class="tile" routerLink="/jobs/new"><mat-icon>add_circle</mat-icon><span>Post a job</span></a>
            <a class="tile" routerLink="/my-jobs"><mat-icon>work</mat-icon><span>My jobs and quotes</span></a>
            <a class="tile" routerLink="/providers"><mat-icon>search</mat-icon><span>Find pros</span></a>
            <a class="tile" routerLink="/messages"><mat-icon>chat</mat-icon><span>Messages</span></a>
          </div>
        }
        @case ('Provider') {
          @if (profile(); as p) {
            @if (p.approvalStatus !== 'Approved') {
              <mat-card appearance="outlined" class="spaced notice">
                <mat-card-content>
                  @if (p.approvalStatus === 'Pending') {
                    Your profile is waiting for approval. Add your services and location so we can review it.
                  } @else { Your profile was not approved. }
                  <div class="actions"><a mat-flat-button routerLink="/profile">Complete profile</a></div>
                </mat-card-content>
              </mat-card>
            }
          }
          <div class="tiles">
            <a class="tile" routerLink="/find-jobs"><mat-icon>search</mat-icon><span>Find jobs</span></a>
            <a class="tile" routerLink="/my-work"><mat-icon>work</mat-icon><span>My work and quotes</span></a>
            <a class="tile" routerLink="/messages"><mat-icon>chat</mat-icon><span>Messages</span></a>
            <a class="tile" routerLink="/profile"><mat-icon>person</mat-icon><span>My profile</span></a>
            <a class="tile" routerLink="/premium"><mat-icon>workspace_premium</mat-icon><span>{{ profile()?.isPremium ? 'Premium' : 'Go Premium' }}</span></a>
          </div>
        }
        @case ('Admin') {
          <div class="tiles">
            <a class="tile" routerLink="/admin" [queryParams]="{ tab: 'overview' }"><mat-icon>insights</mat-icon><span>Overview</span></a>
            <a class="tile" routerLink="/admin" [queryParams]="{ tab: 'providers' }"><mat-icon>verified_user</mat-icon><span>Approve providers</span></a>
            <a class="tile" routerLink="/admin" [queryParams]="{ tab: 'reports' }"><mat-icon>flag</mat-icon><span>Reports</span></a>
            <a class="tile" routerLink="/admin" [queryParams]="{ tab: 'users' }"><mat-icon>group</mat-icon><span>Users</span></a>
          </div>
        }
      }
    }
  `,
})
export class DashboardComponent implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  protected readonly profile = signal<Provider | null>(null);

  ngOnInit(): void {
    if (this.auth.user()?.role === 'Provider') this.api.myProviderProfile().subscribe((p) => this.profile.set(p));
  }
}
