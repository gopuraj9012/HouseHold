import { Component, computed, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule, MatIconRegistry } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';
import { AuthService } from './core/auth.service';
import { RealtimeService } from './core/realtime.service';
import { AvatarComponent } from './shared/avatar.component';

interface NavLink { path: string; label: string; icon: string; short?: string; exact?: boolean; query?: Record<string, string>; }

const LINKS: Record<string, NavLink[]> = {
  Client: [
    { path: '/dashboard', label: 'Home', icon: 'space_dashboard' },
    { path: '/my-jobs', label: 'My jobs', icon: 'work' },
    { path: '/providers', label: 'Find pros', icon: 'search' },
    { path: '/messages', label: 'Messages', icon: 'chat' },
  ],
  Provider: [
    { path: '/dashboard', label: 'Home', icon: 'space_dashboard' },
    { path: '/find-jobs', label: 'Find jobs', icon: 'travel_explore', short: 'Jobs' },
    { path: '/my-work', label: 'My work', icon: 'work' },
    { path: '/messages', label: 'Messages', icon: 'chat' },
    { path: '/premium', label: 'Premium', icon: 'workspace_premium' },
  ],
  Admin: [
    { path: '/dashboard', label: 'Home', icon: 'space_dashboard' },
    { path: '/admin', label: 'Admin', icon: 'admin_panel_settings' },
    { path: '/messages', label: 'Messages', icon: 'chat' },
  ],
};

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive, MatButtonModule, MatIconModule, MatMenuModule, AvatarComponent],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  // Starts the live connection whenever someone is signed in.
  private readonly realtime = inject(RealtimeService);
  protected readonly year = new Date().getFullYear();

  /** Top navigation on wide screens: everything except "Home", which the logo covers. */
  protected readonly links = computed(() => (LINKS[this.auth.user()?.role ?? ''] ?? []).filter((l) => l.path !== '/dashboard'));
  /** Bottom tab bar on phones. Clients get "Post" in the middle. */
  protected readonly tabs = computed<NavLink[]>(() => {
    const role = this.auth.user()?.role ?? '';
    const list = [...(LINKS[role] ?? [])];
    if (role === 'Client') list.splice(2, 0, { path: '/jobs/new', label: 'Post a job', short: 'Post', icon: 'add_circle' });
    return list;
  });

  constructor() {
    inject(MatIconRegistry).setDefaultFontSetClass('material-icons-round');
  }

  logout(): void {
    this.auth.logout();
    this.router.navigate(['/']);
  }
}
