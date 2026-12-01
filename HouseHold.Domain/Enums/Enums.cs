namespace HouseHold.Domain.Enums;

public enum UserRole { Client = 1, Provider = 2, Admin = 3 }
public enum UserStatus { Active = 1, Suspended = 2 }
public enum ApprovalStatus { Pending = 1, Approved = 2, Rejected = 3 }
public enum JobStatus { Open = 1, Booked = 2, InProgress = 3, Completed = 4, Cancelled = 5 }
public enum QuoteStatus { Sent = 1, Accepted = 2, Declined = 3, Withdrawn = 4 }
public enum PaymentGateway { Razorpay = 1, Stripe = 2, Simulated = 99 }
public enum PaymentStatus { Pending = 1, Succeeded = 2, Failed = 3, Refunded = 4 }
public enum SubscriptionPlan { Free = 0, Premium = 1 }
public enum SubscriptionStatus { Active = 1, PastDue = 2, Cancelled = 3 }
public enum ReportTargetType { User = 1, Job = 2, Review = 3, Message = 4 }
public enum ReportStatus { Open = 1, Resolved = 2, Dismissed = 3 }
public enum PaymentPurpose { Job = 1, Premium = 2 }
