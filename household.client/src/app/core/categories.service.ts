import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';

export interface Category {
  id: string;
  name: string;
  slug: string;
  parentId: string | null;
}

@Injectable({ providedIn: 'root' })
export class CategoriesService {
  private readonly http = inject(HttpClient);
  list() {
    return this.http.get<Category[]>('/api/categories');
  }
}
