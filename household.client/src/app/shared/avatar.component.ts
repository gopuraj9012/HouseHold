import { Component, computed, input } from '@angular/core';

const HUES = ['#0f766e', '#0369a1', '#7c3aed', '#be185d', '#c2410c', '#15803d', '#4338ca', '#b45309'];

/** A round avatar showing someone's initials in a colour derived from their name. */
@Component({
  selector: 'app-avatar',
  template: `<span class="avatar" [class.lg]="size() === 'lg'" [class.sm]="size() === 'sm'" [style.background]="color()" aria-hidden="true">{{ initials() }}</span>`,
  styles: `:host { display: inline-flex; }`,
})
export class AvatarComponent {
  readonly name = input.required<string>();
  readonly size = input<'sm' | 'md' | 'lg'>('md');
  protected readonly initials = computed(() =>
    this.name().trim().split(/\s+/).slice(0, 2).map((w) => w[0]?.toUpperCase() ?? '').join('') || '?');
  protected readonly color = computed(() => {
    let h = 0;
    for (const ch of this.name()) h = (h * 31 + ch.charCodeAt(0)) >>> 0;
    return HUES[h % HUES.length];
  });
}
