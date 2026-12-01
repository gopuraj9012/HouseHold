using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using HouseHold.Application.Payments;
using HouseHold.Domain.Enums;
using Microsoft.Extensions.Options;

namespace HouseHold.Infrastructure.Payments;

/// <summary>
/// Razorpay Orders + Standard Checkout. The server creates an order, the browser opens Checkout.js with it,
/// and the server verifies the signature Razorpay returns (HMAC-SHA256 of "order_id|payment_id").
/// </summary>
public class RazorpayGateway(HttpClient http, IOptions<PaymentOptions> options) : IPaymentGateway
{
    private readonly RazorpayOptions _opt = options.Value.Razorpay;

    public PaymentGateway Gateway => PaymentGateway.Razorpay;
    public bool IsConfigured => !string.IsNullOrWhiteSpace(_opt.KeyId) && !string.IsNullOrWhiteSpace(_opt.KeySecret);

    public async Task<CheckoutSession> CreateCheckoutAsync(CheckoutRequest r, CancellationToken ct = default)
    {
        var amount = GatewaySelector.ToMinor(r.Amount);
        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.razorpay.com/v1/orders")
        {
            Content = JsonContent.Create(new
            {
                amount, currency = r.Currency, receipt = r.PaymentId.ToString("N")[..20],
                notes = new { paymentId = r.PaymentId.ToString() },
            }),
        };
        req.Headers.Authorization = Basic();
        using var res = await http.SendAsync(req, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode) throw new PaymentGatewayException($"Razorpay order failed ({(int)res.StatusCode}): {body}");
        var orderId = JsonDocument.Parse(body).RootElement.GetProperty("id").GetString()!;
        return new CheckoutSession(orderId, null, _opt.KeyId, amount);
    }

    public Task<VerifyResult> VerifyAsync(Guid paymentId, string gatewayRef, ConfirmPayload p, CancellationToken ct = default)
    {
        if (p.RazorpayOrderId != gatewayRef || string.IsNullOrEmpty(p.RazorpayPaymentId))
            return Task.FromResult(new VerifyResult(false, null, "Payment details don't match this order."));
        var expected = Signatures.HmacSha256Hex(_opt.KeySecret!, $"{gatewayRef}|{p.RazorpayPaymentId}");
        return Task.FromResult(Signatures.Equal(expected, p.RazorpaySignature)
            ? new VerifyResult(true, p.RazorpayPaymentId, null)
            : new VerifyResult(false, null, "Payment signature is not valid."));
    }

    public WebhookEvent? ParseWebhook(string body, IReadOnlyDictionary<string, string> headers)
    {
        if (string.IsNullOrEmpty(_opt.WebhookSecret) || !headers.TryGetValue("X-Razorpay-Signature", out var sig)) return null;
        if (!Signatures.Equal(Signatures.HmacSha256Hex(_opt.WebhookSecret, body), sig)) return null;

        var root = JsonDocument.Parse(body).RootElement;
        var evt = root.GetProperty("event").GetString();
        if (evt is not ("payment.captured" or "order.paid")) return null;
        var payment = root.GetProperty("payload").GetProperty("payment").GetProperty("entity");
        var orderId = payment.GetProperty("order_id").GetString();
        return orderId is null ? null : new WebhookEvent(orderId, payment.GetProperty("id").GetString(), true);
    }

    private AuthenticationHeaderValue Basic() =>
        new("Basic", Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_opt.KeyId}:{_opt.KeySecret}")));
}

public class PaymentGatewayException(string message) : Exception(message);
