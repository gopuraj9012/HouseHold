namespace HouseHold.Infrastructure.Payments;

public class PaymentOptions
{
    public const string Section = "Payments";

    /// <summary>Lets the simulated gateway stand in when real keys are missing. Never enable in production.</summary>
    public bool AllowSimulated { get; set; }

    public RazorpayOptions Razorpay { get; set; } = new();
    public StripeOptions Stripe { get; set; } = new();
}

public class RazorpayOptions
{
    public string? KeyId { get; set; }
    public string? KeySecret { get; set; }
    public string? WebhookSecret { get; set; }
}

public class StripeOptions
{
    public string? SecretKey { get; set; }
    public string? WebhookSecret { get; set; }
}
