using HouseHold.Domain.Enums;

namespace HouseHold.Application.Payments;

/// <summary>One adapter per gateway. Amounts are in major units (rupees, dollars).</summary>
public interface IPaymentGateway
{
    PaymentGateway Gateway { get; }

    /// <summary>True when keys are configured (or, for the simulated gateway, when it is allowed).</summary>
    bool IsConfigured { get; }

    Task<CheckoutSession> CreateCheckoutAsync(CheckoutRequest request, CancellationToken ct = default);

    /// <summary>Checks a payment the browser says succeeded. Returns the gateway's payment id when it really did.</summary>
    Task<VerifyResult> VerifyAsync(Guid paymentId, string gatewayRef, ConfirmPayload payload, CancellationToken ct = default);

    /// <summary>Validates a webhook and extracts the order/session it is about. Null when the signature is wrong or the event is irrelevant.</summary>
    WebhookEvent? ParseWebhook(string body, IReadOnlyDictionary<string, string> headers);
}

public record CheckoutRequest(
    Guid PaymentId, decimal Amount, string Currency, string Description, string CustomerEmail, string CustomerName,
    string SuccessUrl, string CancelUrl);

/// <summary>What the browser needs to start paying: a Razorpay order, a Stripe redirect, or nothing (simulated).</summary>
public record CheckoutSession(string GatewayRef, string? RedirectUrl, string? PublicKey, long? AmountMinor);

/// <summary>Fields the browser sends back after paying. Razorpay sends three; Stripe sends none (we look the session up).</summary>
public record ConfirmPayload(string? RazorpayPaymentId, string? RazorpayOrderId, string? RazorpaySignature);

public record VerifyResult(bool Paid, string? GatewayPaymentId, string? Error);

public record WebhookEvent(string GatewayRef, string? GatewayPaymentId, bool Paid);

public static class GatewaySelector
{
    /// <summary>Razorpay for India, Stripe everywhere else.</summary>
    public static PaymentGateway ForCountry(string countryCode) =>
        string.Equals(countryCode, "IN", StringComparison.OrdinalIgnoreCase)
            ? PaymentGateway.Razorpay
            : PaymentGateway.Stripe;

    /// <summary>Converts a major-unit amount to the gateway's smallest unit (paise, cents).</summary>
    public static long ToMinor(decimal amount) => (long)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);
}
