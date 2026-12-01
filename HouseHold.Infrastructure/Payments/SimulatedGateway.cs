using HouseHold.Application.Payments;
using HouseHold.Domain.Enums;
using Microsoft.Extensions.Options;

namespace HouseHold.Infrastructure.Payments;

/// <summary>
/// Stands in for a real gateway in development when no keys are set: checkout "succeeds" when the user confirms.
/// Only used when Payments:AllowSimulated is true.
/// </summary>
public class SimulatedGateway(IOptions<PaymentOptions> options) : IPaymentGateway
{
    public PaymentGateway Gateway => PaymentGateway.Simulated;
    public bool IsConfigured => options.Value.AllowSimulated;

    public Task<CheckoutSession> CreateCheckoutAsync(CheckoutRequest r, CancellationToken ct = default) =>
        Task.FromResult(new CheckoutSession($"sim_{r.PaymentId:N}", null, null, GatewaySelector.ToMinor(r.Amount)));

    public Task<VerifyResult> VerifyAsync(Guid paymentId, string gatewayRef, ConfirmPayload payload, CancellationToken ct = default) =>
        Task.FromResult(new VerifyResult(true, $"simpay_{paymentId:N}", null));

    public WebhookEvent? ParseWebhook(string body, IReadOnlyDictionary<string, string> headers) => null;
}

public interface IPaymentGatewayResolver
{
    /// <summary>The gateway for a country, falling back to the simulated one when that gateway has no keys.</summary>
    IPaymentGateway? ForCountry(string countryCode);
    IPaymentGateway Get(PaymentGateway gateway);
}

public class PaymentGatewayResolver(IEnumerable<IPaymentGateway> gateways) : IPaymentGatewayResolver
{
    public IPaymentGateway? ForCountry(string countryCode)
    {
        var real = Get(GatewaySelector.ForCountry(countryCode));
        if (real.IsConfigured) return real;
        var sim = Get(PaymentGateway.Simulated);
        return sim.IsConfigured ? sim : null;
    }

    public IPaymentGateway Get(PaymentGateway gateway) => gateways.Single(g => g.Gateway == gateway);
}
