import { Component, inject, OnInit, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { ApiService } from '../../core/api.service';
import { CategoriesService } from '../../core/categories.service';
import { problemMessage } from '../../core/errors';
import { currentPosition } from '../../core/geo';
import { Provider } from '../../core/models';

@Component({
  selector: 'app-profile',
  imports: [ReactiveFormsModule, MatButtonModule, MatCardModule, MatCheckboxModule, MatFormFieldModule, MatIconModule, MatInputModule],
  templateUrl: './profile.component.html',
})
export class ProfileComponent implements OnInit {
  private readonly api = inject(ApiService);
  protected readonly categories = toSignal(inject(CategoriesService).list(), { initialValue: [] });
  protected readonly profile = signal<Provider | null>(null);
  protected readonly selected = signal<Set<string>>(new Set());
  protected readonly error = signal<string | null>(null);
  protected readonly saved = signal(false);
  protected readonly busy = signal(false);
  protected readonly form = inject(FormBuilder).group({
    bio: ['', Validators.maxLength(1000)],
    yearsOfExperience: [0, [Validators.required, Validators.min(0), Validators.max(60)]],
    serviceRadiusKm: [10, [Validators.required, Validators.min(1), Validators.max(200)]],
    latitude: [null as number | null, [Validators.min(-90), Validators.max(90)]],
    longitude: [null as number | null, [Validators.min(-180), Validators.max(180)]],
  });

  ngOnInit(): void {
    this.api.myProviderProfile().subscribe((p) => {
      this.profile.set(p);
      this.selected.set(new Set(p.categories.map((c) => c.id)));
      this.form.patchValue({
        bio: p.bio ?? '', yearsOfExperience: p.yearsOfExperience, serviceRadiusKm: p.serviceRadiusKm,
        latitude: p.latitude, longitude: p.longitude,
      });
    });
  }

  protected toggle(id: string, on: boolean): void {
    const next = new Set(this.selected());
    if (on) next.add(id); else next.delete(id);
    this.selected.set(next);
  }

  protected async locate(): Promise<void> {
    const pos = await currentPosition();
    if (pos) this.form.patchValue({ latitude: pos.lat, longitude: pos.lng });
    else this.error.set('Could not get your location. You can type it in instead.');
  }

  protected save(): void {
    if (this.form.invalid) return this.form.markAllAsTouched();
    if (this.selected().size === 0) { this.error.set('Pick at least one service.'); return; }
    const v = this.form.getRawValue();
    this.busy.set(true);
    this.error.set(null);
    this.saved.set(false);
    this.api.updateProviderProfile({
      bio: v.bio || null, yearsOfExperience: v.yearsOfExperience ?? 0, serviceRadiusKm: v.serviceRadiusKm ?? 10,
      latitude: v.latitude, longitude: v.longitude, categoryIds: [...this.selected()],
    }).subscribe({
      next: (p) => { this.profile.set(p); this.saved.set(true); this.busy.set(false); },
      error: (e) => { this.error.set(problemMessage(e)); this.busy.set(false); },
    });
  }
}
