import { inject } from '@angular/core';
import { Router, Routes } from '@angular/router';
import { authGuard } from './core/auth.guard';
import { roleGuard } from './core/role.guard';

export const routes: Routes = [
  { path: '', loadComponent: () => import('./pages/home/home.component').then((m) => m.HomeComponent) },
  { path: 'login', loadComponent: () => import('./pages/login/login.component').then((m) => m.LoginComponent) },
  { path: 'register', loadComponent: () => import('./pages/register/register.component').then((m) => m.RegisterComponent) },
  { path: 'providers', loadComponent: () => import('./pages/providers/providers.component').then((m) => m.ProvidersComponent) },
  {
    path: 'providers/:id',
    loadComponent: () => import('./pages/provider-detail/provider-detail.component').then((m) => m.ProviderDetailComponent),
  },
  {
    path: 'dashboard',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/dashboard/dashboard.component').then((m) => m.DashboardComponent),
  },
  // Client
  {
    path: 'jobs/new',
    canActivate: [roleGuard('Client')],
    loadComponent: () => import('./pages/post-job/post-job.component').then((m) => m.PostJobComponent),
  },
  {
    path: 'my-jobs',
    canActivate: [roleGuard('Client')],
    loadComponent: () => import('./pages/my-jobs/my-jobs.component').then((m) => m.MyJobsComponent),
  },
  // Provider
  {
    path: 'find-jobs',
    canActivate: [roleGuard('Provider')],
    loadComponent: () => import('./pages/find-jobs/find-jobs.component').then((m) => m.FindJobsComponent),
  },
  {
    path: 'my-work',
    canActivate: [roleGuard('Provider')],
    loadComponent: () => import('./pages/my-work/my-work.component').then((m) => m.MyWorkComponent),
  },
  {
    path: 'premium',
    canActivate: [roleGuard('Provider')],
    loadComponent: () => import('./pages/premium/premium.component').then((m) => m.PremiumComponent),
  },
  {
    path: 'profile',
    canActivate: [roleGuard('Provider')],
    loadComponent: () => import('./pages/profile/profile.component').then((m) => m.ProfileComponent),
  },
  // Shared
  {
    path: 'jobs/:id',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/job-detail/job-detail.component').then((m) => m.JobDetailComponent),
  },
  {
    path: 'messages',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/messages/messages.component').then((m) => m.MessagesComponent),
  },
  {
    path: 'messages/:id',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/messages/messages.component').then((m) => m.MessagesComponent),
  },
  // Admin
  {
    path: 'admin',
    canActivate: [roleGuard('Admin')],
    loadComponent: () => import('./pages/admin/admin.component').then((m) => m.AdminComponent),
  },
  { path: 'admin/approvals', redirectTo: () => inject(Router).parseUrl('/admin?tab=providers') },
  { path: '**', redirectTo: '' },
];
