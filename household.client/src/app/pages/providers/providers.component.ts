import { AvatarComponent } from '../../shared/avatar.component';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatChipsModule } from '@angular/material/chips';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { ApiService } from '../../core/api.service';
import { CategoriesService } from '../../core/categories.service';
import { currentPosition } from '../../core/geo';
import { Provider } from '../../core/models';
import { problemMessage } from '../../core/errors';

@Component({
  selector: 'app-providers',
  imports: [RouterLink, MatButtonModule, MatCardModule, MatChipsModule, MatFormFieldModule, MatIconModule, MatSelectModule, AvatarComponent],
  styles: `
    .name-row { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; font-size: 1.02rem; }
    .meta-line { margin-top: 4px; }
    .bio { color: var(--ink-2); margin: 12px 0 0; display: -webkit-box; -webkit-line-clamp: 2; -webkit-box-orient: vertical; overflow: hidden; line-height: 1.5; }
    .pro.is-premium { border-color: #fde68a !important; background: linear-gradient(180deg, #fffdf5, #fff); }
  `,
  templateUrl: './providers.component.html',
})
export class ProvidersComponent {
  readonly categoryId = input<string>();
  private readonly api = inject(ApiService);
  private readonly router = inject(Router);
  protected readonly categories = toSignal(inject(CategoriesService).list(), { initialValue: [] });
  protected readonly providers = signal<Provider[] | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly near = signal<{ lat: number; lng: number } | null>(null);
  protected readonly categoryName = computed(() => this.categories().find((c) => c.id === this.categoryId())?.name);

  constructor() {
    effect(() => this.load(this.categoryId(), this.near()));
  }

  protected pick(id: string | null): void {
    this.router.navigate([], { queryParams: { categoryId: id || null } });
  }

  protected async useLocation(): Promise<void> {
    const pos = await currentPosition();
    if (pos) this.near.set(pos);
    else this.error.set('Location is not available. Showing providers everywhere.');
  }

  private load(categoryId: string | undefined, near: { lat: number; lng: number } | null): void {
    this.providers.set(null);
    this.api.searchProviders({ categoryId, lat: near?.lat, lng: near?.lng, radiusKm: 25 }).subscribe({
      next: (p) => this.providers.set(p),
      error: (e) => { this.error.set(problemMessage(e)); this.providers.set([]); },
    });
  }
}
