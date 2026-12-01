import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { Provider } from '../../core/models';

interface Tile { link: string; query?: Record<string, string>; icon: string; title: string; text: string; color: string; bg: string; }

const TILES: Record<string, Tile[]> = {
  Client: [
    { link: '/jobs/new', icon: 'add_circle', title: 'Post a job', text: 'Describe the work and get quotes', color: '#0f766e', bg: '#ccfbf1' },
    { link: '/my-jobs', icon: 'work', title: 'My jobs', text: 'Quotes, bookings and payments', color: '#0369a1', bg: '#e0f2fe' },
    { link: '/providers', icon: 'search', title: 'Find pros', text: 'Browse rated pros near you', color: '#7c3aed', bg: '#ede9fe' },
    { link: '/messages', icon: 'chat', title: 'Messages', text: 'Chat with your pros', color: '#be185d', bg: '#fce7f3' },
  ],
  Provider: [
    { link: '/find-jobs', icon: 'travel_explore', title: 'Find jobs', text: 'Open jobs in your area', color: '#0f766e', bg: '#ccfbf1' },
    { link: '/my-work', icon: 'work', title: 'My work', text: 'Booked jobs and your quotes', color: '#0369a1', bg: '#e0f2fe' },
    { link: '/messages', icon: 'chat', title: 'Messages', text: 'Chat with your clients', color: '#be185d', bg: '#fce7f3' },
    { link: '/profile', icon: 'person', title: 'My profile', text: 'Services, area and bio', color: '#7c3aed', bg: '#ede9fe' },
    { link: '/premium', icon: 'workspace_premium', title: 'Premium', text: 'Unlimited quotes, top of search', color: '#b45309', bg: '#fef3c7' },
  ],
  Admin: [
    { link: '/admin', query: { tab: 'overview' }, icon: 'insights', title: 'Overview', text: 'Users, jobs and earnings', color: '#0f766e', bg: '#ccfbf1' },
    { link: '/admin', query: { tab: 'providers' }, icon: 'verified_user', title: 'Approve providers', text: 'Review new sign-ups', color: '#0369a1', bg: '#e0f2fe' },
    { link: '/admin', query: { tab: 'reports' }, icon: 'flag', title: 'Reports', text: 'Things users flagged', color: '#b91c1c', bg: '#fee2e2' },
    { link: '/admin', query: { tab: 'users' }, icon: 'group', title: 'Users', text: 'Search, suspend, restore', color: '#7c3aed', bg: '#ede9fe' },
  ],
};

const SUBTITLE: Record<string, string> = {
  Client: 'What needs doing at home today?',
  Provider: 'Here is your work at a glance.',
  Admin: 'Keep the marketplace safe and running smoothly.',
};

@Component({
  selector: 'app-dashboard',
  imports: [RouterLink, MatButtonModule, MatCardModule, MatIconModule],
  template: `
    @if (auth.user(); as user) {
      <section class="welcome">
        <div>
          <span class="hello">{{ greeting() }},</span>
          <h1>{{ firstName() }} 👋</h1>
          <p>{{ subtitle() }}</p>
        </div>
        @switch (user.role) {
          @case ('Client') { <a mat-flat-button class="btn-lg btn-light" routerLink="/jobs/new"><mat-icon>add</mat-icon> Post a job</a> }
          @case ('Provider') { <a mat-flat-button class="btn-lg btn-light" routerLink="/find-jobs"><mat-icon>travel_explore</mat-icon> Find jobs</a> }
          @case ('Admin') { <a mat-flat-button class="btn-lg btn-light" routerLink="/admin">Open admin panel</a> }
        }
      </section>

      @if (profile(); as p) {
        @if (p.approvalStatus !== 'Approved') {
          <mat-card appearance="outlined" class="spaced notice">
            <mat-card-content class="notice-row">
              <mat-icon>hourglass_top</mat-icon>
              <div class="grow">
                @if (p.approvalStatus === 'Pending') {
                  <strong>Your profile is waiting for approval</strong>
                  <div class="muted">Add your services and location so our team can review it.</div>
                } @else { <strong>Your profile was not approved.</strong> }
              </div>
              <a mat-flat-button routerLink="/profile">Complete profile</a>
            </mat-card-content>
          </mat-card>
        } @else if (!p.isPremium) {
          <a class="premium-strip" routerLink="/premium">
            <mat-icon>workspace_premium</mat-icon>
            <span><strong>Go Premium</strong> for unlimited quotes and the top spot in search.</span>
            <mat-icon>arrow_forward</mat-icon>
          </a>
        }
      }

      <div class="tiles">
        @for (t of tiles(); track t.title) {
          <a class="tile" [routerLink]="t.link" [queryParams]="t.query">
            <span class="tile-icon" [style.background]="t.bg" [style.color]="t.color"><mat-icon>{{ t.icon }}</mat-icon></span>
            <strong>{{ t.title }}</strong>
            <small>{{ t.text }}</small>
          </a>
        }
      </div>
    }
  `,
  styles: `
    .welcome { display: flex; justify-content: space-between; align-items: center; gap: 20px; flex-wrap: wrap; padding: 28px 32px; border-radius: 24px; color: #fff; margin-bottom: 24px;
      background: radial-gradient(500px 240px at 100% 0, rgba(253, 230, 138, 0.35), transparent 60%), var(--gradient); box-shadow: var(--shadow); }
    .hello { opacity: 0.85; font-weight: 600; }
    h1 { margin: 2px 0 6px; font-size: clamp(1.6rem, 4vw, 2.2rem); font-weight: 800; letter-spacing: -0.03em; }
    p { margin: 0; opacity: 0.9; }
    .notice-row { display: flex; align-items: center; gap: 14px; flex-wrap: wrap; }
    .notice-row > .mat-icon { color: var(--accent-700); }
    .premium-strip { display: flex; align-items: center; gap: 12px; padding: 14px 18px; border-radius: 16px; margin-bottom: 20px; text-decoration: none; color: #78350f;
      background: linear-gradient(90deg, #fef3c7, #fffbeb); border: 1px solid #fde68a; }
    .premium-strip span { flex: 1; }
    .premium-strip .mat-icon:first-child { color: var(--accent); }
    @media (max-width: 599px) { .welcome { padding: 22px 20px; } .tiles { grid-template-columns: 1fr 1fr; } }
  `,
})
export class DashboardComponent implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  protected readonly profile = signal<Provider | null>(null);
  protected readonly tiles = computed(() => TILES[this.auth.user()?.role ?? ''] ?? []);
  protected readonly subtitle = computed(() => SUBTITLE[this.auth.user()?.role ?? ''] ?? '');
  protected readonly firstName = computed(() => (this.auth.user()?.fullName ?? '').split(' ')[0]);
  protected readonly greeting = computed(() => {
    const h = new Date().getHours();
    return h < 12 ? 'Good morning' : h < 17 ? 'Good afternoon' : 'Good evening';
  });

  ngOnInit(): void {
    if (this.auth.user()?.role === 'Provider') this.api.myProviderProfile().subscribe((p) => this.profile.set(p));
  }
}
