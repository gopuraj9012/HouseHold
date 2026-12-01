import { Component, computed, inject, input } from '@angular/core';
import { Router } from '@angular/router';
import { MatTabsModule } from '@angular/material/tabs';
import { AdminOverviewComponent } from './admin-overview.component';
import { AdminProvidersComponent } from './admin-providers.component';
import { AdminUsersComponent } from './admin-users.component';
import { AdminJobsComponent } from './admin-jobs.component';
import { AdminReviewsComponent } from './admin-reviews.component';
import { AdminReportsComponent } from './admin-reports.component';
import { AdminCategoriesComponent } from './admin-categories.component';
import { AdminPaymentsComponent } from './admin-payments.component';

const TABS = ['overview', 'providers', 'reports', 'users', 'jobs', 'reviews', 'categories', 'payments'] as const;

@Component({
  selector: 'app-admin',
  imports: [
    MatTabsModule, AdminOverviewComponent, AdminProvidersComponent, AdminUsersComponent, AdminJobsComponent,
    AdminReviewsComponent, AdminReportsComponent, AdminCategoriesComponent, AdminPaymentsComponent,
  ],
  template: `
    <h1 class="page-title">Admin</h1>
    <mat-tab-group [selectedIndex]="index()" (selectedIndexChange)="go($event)" mat-stretch-tabs="false" animationDuration="0ms">
      <mat-tab label="Overview"><ng-template matTabContent><app-admin-overview class="tab-body" (open)="goTo($event)" /></ng-template></mat-tab>
      <mat-tab label="Providers"><ng-template matTabContent><app-admin-providers class="tab-body" /></ng-template></mat-tab>
      <mat-tab label="Reports"><ng-template matTabContent><app-admin-reports class="tab-body" /></ng-template></mat-tab>
      <mat-tab label="Users"><ng-template matTabContent><app-admin-users class="tab-body" /></ng-template></mat-tab>
      <mat-tab label="Jobs"><ng-template matTabContent><app-admin-jobs class="tab-body" /></ng-template></mat-tab>
      <mat-tab label="Reviews"><ng-template matTabContent><app-admin-reviews class="tab-body" /></ng-template></mat-tab>
      <mat-tab label="Categories"><ng-template matTabContent><app-admin-categories class="tab-body" /></ng-template></mat-tab>
      <mat-tab label="Payments"><ng-template matTabContent><app-admin-payments class="tab-body" /></ng-template></mat-tab>
    </mat-tab-group>
  `,
  styles: `:host ::ng-deep .tab-body { display: block; padding-top: 16px; }`,
})
export class AdminComponent {
  /** The open tab, kept in the URL so a refresh or a shared link lands on it. */
  readonly tab = input<string>();
  private readonly router = inject(Router);
  protected readonly index = computed(() => Math.max(0, TABS.indexOf((this.tab() ?? 'overview') as (typeof TABS)[number])));

  protected go(i: number): void { this.goTo(TABS[i]); }
  protected goTo(tab: string): void { this.router.navigate(['/admin'], { queryParams: { tab }, replaceUrl: true }); }
}
