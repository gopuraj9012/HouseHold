using HouseHold.Domain.Enums;

namespace HouseHold.Application.Payments;

/// <summary>One adapter per gateway (Razorpay, Stripe). Implemented in step 4.</summary>
public interface IPaymentGateway
{
    PaymentGateway Gateway { get; }
    Task<CheckoutSession> CreateCheckoutAsync(CheckoutRequest request, CancellationToken ct = default);
}

public record CheckoutRequest(Guid PaymentId, decimal Amount, string Currency, string CustomerEmail);
public record CheckoutSession(string GatewayRef, string? RedirectUrl, string? ClientSecret);

public static class GatewaySelector
{
    /// <summary>Razorpay for India, Stripe everywhere else.</summary>
    public static PaymentGateway ForCountry(string countryCode) =>
        string.Equals(countryCode, "IN", StringComparison.OrdinalIgnoreCase)
            ? PaymentGateway.Razorpay
            : PaymentGateway.Stripe;
}
