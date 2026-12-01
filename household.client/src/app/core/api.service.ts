import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { ChatMessage, Conversation, CreateJob, Job, Provider, Quote, Review } from './models';

function params(obj: Record<string, unknown>): HttpParams {
  let p = new HttpParams();
  for (const [k, v] of Object.entries(obj)) if (v !== null && v !== undefined && v !== '') p = p.set(k, String(v));
  return p;
}

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  // Providers
  searchProviders(f: { categoryId?: string | null; lat?: number | null; lng?: number | null; radiusKm?: number }) {
    return this.http.get<Provider[]>('/api/providers', { params: params(f) });
  }
  provider(id: string) { return this.http.get<Provider>(`/api/providers/${id}`); }
  providerReviews(id: string) { return this.http.get<Review[]>(`/api/providers/${id}/reviews`); }
  myProviderProfile() { return this.http.get<Provider>('/api/providers/me'); }
  updateProviderProfile(body: {
    bio: string | null; yearsOfExperience: number; serviceRadiusKm: number;
    latitude: number | null; longitude: number | null; categoryIds: string[];
  }) { return this.http.put<Provider>('/api/providers/me', body); }

  // Jobs (client)
  createJob(body: CreateJob) { return this.http.post<Job>('/api/jobs', body); }
  myJobs() { return this.http.get<Job[]>('/api/jobs/mine'); }
  job(id: string) { return this.http.get<Job>(`/api/jobs/${id}`); }
  jobQuotes(id: string) { return this.http.get<Quote[]>(`/api/jobs/${id}/quotes`); }
  acceptQuote(quoteId: string) { return this.http.post<void>(`/api/jobs/quotes/${quoteId}/accept`, null); }
  cancelJob(id: string) { return this.http.post<void>(`/api/jobs/${id}/cancel`, null); }
  review(id: string, rating: number, comment: string | null) {
    return this.http.post<void>(`/api/jobs/${id}/review`, { rating, comment });
  }

  // Jobs (provider)
  openJobs(f: { categoryId?: string | null; lat?: number | null; lng?: number | null; radiusKm?: number | null } = {}) {
    return this.http.get<Job[]>('/api/jobs/open', { params: params(f) });
  }
  assignedJobs() { return this.http.get<Job[]>('/api/jobs/assigned'); }
  myQuotes() { return this.http.get<Quote[]>('/api/jobs/quotes/mine'); }
  sendQuote(jobId: string, body: { price: number; message: string | null; availableDate: string | null }) {
    return this.http.post<Quote>(`/api/jobs/${jobId}/quotes`, body);
  }
  withdrawQuote(quoteId: string) { return this.http.post<void>(`/api/jobs/quotes/${quoteId}/withdraw`, null); }
  completeJob(id: string) { return this.http.post<void>(`/api/jobs/${id}/complete`, null); }

  // Chat
  conversations() { return this.http.get<Conversation[]>('/api/conversations'); }
  messages(id: string) { return this.http.get<ChatMessage[]>(`/api/conversations/${id}/messages`); }
  sendMessage(id: string, body: string) { return this.http.post<ChatMessage>(`/api/conversations/${id}/messages`, { body }); }
  markRead(id: string) { return this.http.post<void>(`/api/conversations/${id}/read`, null); }

  // Admin
  pendingProviders() { return this.http.get<Provider[]>('/api/admin/providers/pending'); }
  approveProvider(id: string) { return this.http.post<void>(`/api/admin/providers/${id}/approve`, null); }
  rejectProvider(id: string) { return this.http.post<void>(`/api/admin/providers/${id}/reject`, null); }
}
