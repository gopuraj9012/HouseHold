import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { catchError, of } from 'rxjs';
import { CategoriesService, Category } from '../../core/categories.service';
import { AuthService } from '../../core/auth.service';

const ICONS: Record<string, string> = {
  'home-repairs': 'handyman',
  cleaning: 'cleaning_services',
  delivery: 'local_shipping',
  landscaping: 'yard',
  'furniture-assembly': 'chair',
};

@Component({
  selector: 'app-home',
  imports: [RouterLink, MatButtonModule, MatCardModule, MatIconModule],
  templateUrl: './home.component.html',
  styleUrl: './home.component.css',
})
export class HomeComponent {
  protected readonly auth = inject(AuthService);
  protected readonly categories = toSignal(
    inject(CategoriesService).list().pipe(catchError(() => of(null as Category[] | null))),
  );
  protected icon(slug: string): string {
    return ICONS[slug] ?? 'home';
  }
}
