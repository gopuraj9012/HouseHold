export interface CategoryRef { id: string; name: string; }

export interface Provider {
  id: string;
  fullName: string;
  bio: string | null;
  photoUrl: string | null;
  yearsOfExperience: number;
  serviceRadiusKm: number;
  latitude: number | null;
  longitude: number | null;
  approvalStatus: 'Pending' | 'Approved' | 'Rejected';
  avgRating: number;
  reviewCount: number;
  isPremium: boolean;
  categories: CategoryRef[];
  distanceKm: number | null;
}

export interface Review { id: string; rating: number; comment: string | null; clientName: string; createdAt: string; }

export type JobStatus = 'Open' | 'Booked' | 'InProgress' | 'Completed' | 'Cancelled';
export type QuoteStatus = 'Sent' | 'Accepted' | 'Declined' | 'Withdrawn';

export interface Quote {
  id: string;
  jobId: string;
  providerId: string;
  providerName: string;
  providerRating: number;
  providerReviewCount: number;
  providerIsPremium: boolean;
  price: number;
  currency: string;
  message: string | null;
  availableDate: string | null;
  status: QuoteStatus;
  conversationId: string | null;
  createdAt: string;
  jobTitle: string | null;
}

export interface Job {
  id: string;
  clientId: string;
  clientName: string;
  categoryId: string;
  categoryName: string;
  title: string;
  description: string;
  city: string;
  addressLine: string | null;
  latitude: number | null;
  longitude: number | null;
  preferredDate: string | null;
  budgetMin: number | null;
  budgetMax: number | null;
  currency: string;
  status: JobStatus;
  assignedProviderId: string | null;
  quoteCount: number;
  hasReview: boolean;
  createdAt: string;
  distanceKm: number | null;
  myQuote: Quote | null;
}

export interface CreateJob {
  categoryId: string;
  title: string;
  description: string;
  address: { line1: string; city: string; postalCode?: string | null; latitude?: number | null; longitude?: number | null };
  preferredDate?: string | null;
  budgetMin?: number | null;
  budgetMax?: number | null;
}

export interface Conversation {
  id: string;
  jobId: string;
  jobTitle: string;
  otherUserId: string;
  otherName: string;
  lastMessage: string | null;
  lastMessageAt: string | null;
  unread: number;
}

export interface ChatMessage {
  id: string;
  conversationId: string;
  senderId: string;
  body: string;
  createdAt: string;
  readAt: string | null;
}
