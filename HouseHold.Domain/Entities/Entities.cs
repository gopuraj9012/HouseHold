using HouseHold.Domain.Enums;
using NetTopologySuite.Geometries;

namespace HouseHold.Domain.Entities;

public abstract class Entity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class ClientProfile
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = "";
    public Guid? DefaultAddressId { get; set; }
    public Address? DefaultAddress { get; set; }
}

public class ProviderProfile
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = "";
    public string? Bio { get; set; }
    public string? PhotoUrl { get; set; }
    public string? IdDocumentUrl { get; set; }
    public int ServiceRadiusKm { get; set; } = 10;
    public Point? Location { get; set; }
    public int YearsOfExperience { get; set; }
    public ApprovalStatus ApprovalStatus { get; set; } = ApprovalStatus.Pending;
    public decimal AvgRating { get; set; }
    public int ReviewCount { get; set; }
    public bool IsPremium { get; set; }
    public DateTime? PremiumUntil { get; set; }
    public List<ProviderCategory> Categories { get; set; } = new();
}

public class Category : Entity
{
    public string Name { get; set; } = "";
    public string Slug { get; set; } = "";
    public Guid? ParentId { get; set; }
    public Category? Parent { get; set; }
    public bool IsActive { get; set; } = true;
}

public class ProviderCategory
{
    public Guid ProviderId { get; set; }
    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }
}

public class Address : Entity
{
    public Guid UserId { get; set; }
    public string Line1 { get; set; } = "";
    public string City { get; set; } = "";
    public string PostalCode { get; set; } = "";
    public string CountryCode { get; set; } = "";
    public Point? Location { get; set; }
}

public class Job : Entity
{
    public Guid ClientId { get; set; }
    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public Guid AddressId { get; set; }
    public Address? Address { get; set; }
    public DateOnly? PreferredDate { get; set; }
    public decimal? BudgetMin { get; set; }
    public decimal? BudgetMax { get; set; }
    public string Currency { get; set; } = "INR";
    public JobStatus Status { get; set; } = JobStatus.Open;
    public Guid? AssignedProviderId { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? PaidAt { get; set; }
    public List<JobPhoto> Photos { get; set; } = new();
    public List<Quote> Quotes { get; set; } = new();
}

public class JobPhoto : Entity
{
    public Guid JobId { get; set; }
    public string BlobUrl { get; set; } = "";
}

public class Quote : Entity
{
    public Guid JobId { get; set; }
    public Job? Job { get; set; }
    public Guid ProviderId { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = "INR";
    public string? Message { get; set; }
    public DateOnly? AvailableDate { get; set; }
    public QuoteStatus Status { get; set; } = QuoteStatus.Sent;
}

public class Conversation : Entity
{
    public Guid JobId { get; set; }
    public Job? Job { get; set; }
    public Guid ClientId { get; set; }
    public Guid ProviderId { get; set; }
    public List<Message> Messages { get; set; } = new();
}

public class Message : Entity
{
    public Guid ConversationId { get; set; }
    public Guid SenderId { get; set; }
    public string Body { get; set; } = "";
    public string? AttachmentUrl { get; set; }
    public DateTime? ReadAt { get; set; }
}

public class Review : Entity
{
    public Guid JobId { get; set; }
    public Guid ProviderId { get; set; }
    public Guid ClientId { get; set; }
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public bool IsHidden { get; set; }
}

public class Payment : Entity
{
    public PaymentPurpose Purpose { get; set; } = PaymentPurpose.Job;
    public Guid PayerId { get; set; }
    public Guid? JobId { get; set; }
    public Guid? QuoteId { get; set; }
    /// <summary>The provider who earns from a job payment, or who buys Premium.</summary>
    public Guid? ProviderId { get; set; }
    public PaymentGateway Gateway { get; set; }
    /// <summary>Razorpay order id or Stripe Checkout session id.</summary>
    public string? GatewayRef { get; set; }
    /// <summary>Razorpay payment id or Stripe payment intent id, set once paid.</summary>
    public string? GatewayPaymentId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "INR";
    public decimal Commission { get; set; }
    public decimal ProviderShare { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public DateTime? PaidAt { get; set; }
    public string? FailureReason { get; set; }
}

public class Subscription : Entity
{
    public Guid ProviderId { get; set; }
    public SubscriptionPlan Plan { get; set; } = SubscriptionPlan.Premium;
    public PaymentGateway Gateway { get; set; }
    public string? GatewaySubscriptionId { get; set; }
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;
    public DateTime CurrentPeriodEnd { get; set; }
}

public class Report : Entity
{
    public Guid ReporterId { get; set; }
    public ReportTargetType TargetType { get; set; }
    public Guid TargetId { get; set; }
    public string Reason { get; set; } = "";
    public ReportStatus Status { get; set; } = ReportStatus.Open;
    public Guid? ResolvedBy { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public string? AdminNote { get; set; }
}
