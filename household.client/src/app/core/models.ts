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
  premiumUntil: string | null;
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
  paidAt: string | null;
  reviewId: string | null;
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

// Payments
export interface RazorpayCheckout { keyId: string; orderId: string; amount: number; currency: string; name: string; email: string; }

export interface Checkout {
  paymentId: string;
  gateway: 'Razorpay' | 'Stripe' | 'Simulated';
  amount: number;
  currency: string;
  description: string;
  redirectUrl: string | null;
  razorpay: RazorpayCheckout | null;
}

export interface Payment {
  id: string;
  purpose: 'Job' | 'Premium';
  jobId: string | null;
  jobTitle: string | null;
  gateway: string;
  amount: number;
  currency: string;
  commission: number;
  providerShare: number;
  status: 'Pending' | 'Succeeded' | 'Failed' | 'Refunded';
  createdAt: string;
  paidAt: string | null;
}

export interface PremiumInfo {
  isPremium: boolean;
  premiumUntil: string | null;
  price: number;
  currency: string;
  days: number;
  freeQuotesPerMonth: number;
}

export type ReportTarget = 'User' | 'Job' | 'Review' | 'Message';

// Admin
export interface MoneyTotal { currency: string; gross: number; commission: number; }

export interface AdminStats {
  clients: number;
  providers: number;
  pendingProviders: number;
  suspendedUsers: number;
  openJobs: number;
  bookedJobs: number;
  completedJobs: number;
  openReports: number;
  premiumProviders: number;
  revenue: MoneyTotal[];
}

export interface AdminUser {
  id: string;
  email: string;
  fullName: string;
  role: 'Client' | 'Provider' | 'Admin';
  status: 'Active' | 'Suspended';
  countryCode: string;
  createdAt: string;
  approvalStatus: string | null;
  isPremium: boolean;
}

export interface AdminJob {
  id: string;
  title: string;
  categoryName: string;
  city: string;
  clientName: string;
  providerName: string | null;
  status: JobStatus;
  budgetMax: number | null;
  currency: string;
  quoteCount: number;
  isPaid: boolean;
  createdAt: string;
}

export interface AdminReview {
  id: string;
  jobId: string;
  jobTitle: string;
  providerId: string;
  providerName: string;
  clientName: string;
  rating: number;
  comment: string | null;
  isHidden: boolean;
  createdAt: string;
}

export interface AdminReport {
  id: string;
  targetType: ReportTarget;
  targetId: string;
  targetSummary: string;
  reason: string;
  reporterName: string;
  status: 'Open' | 'Resolved' | 'Dismissed';
  adminNote: string | null;
  createdAt: string;
  resolvedAt: string | null;
}

export interface AdminCategory { id: string; name: string; slug: string; isActive: boolean; providerCount: number; jobCount: number; }

export interface AdminPayment {
  id: string;
  purpose: 'Job' | 'Premium';
  payerName: string;
  jobTitle: string | null;
  gateway: string;
  amount: number;
  currency: string;
  commission: number;
  status: string;
  createdAt: string;
  paidAt: string | null;
}
