using System.Net.Http.Headers;
using System.Text.Json;
using HouseHold.Application.Payments;
using HouseHold.Domain.Enums;
using Microsoft.Extensions.Options;

namespace HouseHold.Infrastructure.Payments;

/// <summary>
/// Stripe Checkout. The server creates a Checkout Session and the browser is redirected to Stripe.
/// On return the server looks the session up; webhooks (checkout.session.completed) confirm it too.
/// </summary>
public class StripeGateway(HttpClient http, IOptions<PaymentOptions> options, TimeProvider clock) : IPaymentGateway
{
    private readonly StripeOptions _opt = options.Value.Stripe;
    private static readonly TimeSpan Tolerance = TimeSpan.FromMinutes(5);

    public PaymentGateway Gateway => PaymentGateway.Stripe;
    public bool IsConfigured => !string.IsNullOrWhiteSpace(_opt.SecretKey);

    public async Task<CheckoutSession> CreateCheckoutAsync(CheckoutRequest r, CancellationToken ct = default)
    {
        var form = new Dictionary<string, string>
        {
            ["mode"] = "payment",
            ["success_url"] = r.SuccessUrl,
            ["cancel_url"] = r.CancelUrl,
            ["client_reference_id"] = r.PaymentId.ToString(),
            ["customer_email"] = r.CustomerEmail,
            ["metadata[paymentId]"] = r.PaymentId.ToString(),
            ["line_items[0][quantity]"] = "1",
            ["line_items[0][price_data][currency]"] = r.Currency.ToLowerInvariant(),
            ["line_items[0][price_data][unit_amount]"] = GatewaySelector.ToMinor(r.Amount).ToString(),
            ["line_items[0][price_data][product_data][name]"] = r.Description,
        };
        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.stripe.com/v1/checkout/sessions")
        {
            Content = new FormUrlEncodedContent(form),
        };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _opt.SecretKey);
        using var res = await http.SendAsync(req, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode) throw new PaymentGatewayException($"Stripe session failed ({(int)res.StatusCode}): {body}");
        var root = JsonDocument.Parse(body).RootElement;
        return new CheckoutSession(root.GetProperty("id").GetString()!, root.GetProperty("url").GetString(), null, null);
    }

    public async Task<VerifyResult> VerifyAsync(Guid paymentId, string gatewayRef, ConfirmPayload p, CancellationToken ct = default)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, $"https://api.stripe.com/v1/checkout/sessions/{Uri.EscapeDataString(gatewayRef)}");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _opt.SecretKey);
        using var res = await http.SendAsync(req, ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode) return new VerifyResult(false, null, $"Stripe lookup failed ({(int)res.StatusCode}).");
        var root = JsonDocument.Parse(body).RootElement;
        var paid = root.GetProperty("payment_status").GetString() == "paid";
        var intent = root.TryGetProperty("payment_intent", out var pi) && pi.ValueKind == JsonValueKind.String ? pi.GetString() : null;
        return paid ? new VerifyResult(true, intent, null) : new VerifyResult(false, null, "Payment is not complete yet.");
    }

    public WebhookEvent? ParseWebhook(string body, IReadOnlyDictionary<string, string> headers)
    {
        if (string.IsNullOrEmpty(_opt.WebhookSecret) || !headers.TryGetValue("Stripe-Signature", out var header)) return null;

        // Header looks like: t=1700000000,v1=hexsig[,v1=...]
        var parts = header.Split(',').Select(x => x.Split('=', 2)).Where(x => x.Length == 2).ToList();
        var t = parts.FirstOrDefault(x => x[0] == "t")?[1];
        if (t is null || !long.TryParse(t, out var ts)) return null;
        if ((clock.GetUtcNow() - DateTimeOffset.FromUnixTimeSeconds(ts)).Duration() > Tolerance) return null;
        var expected = Signatures.HmacSha256Hex(_opt.WebhookSecret, $"{t}.{body}");
        if (!parts.Where(x => x[0] == "v1").Any(x => Signatures.Equal(expected, x[1]))) return null;

        var root = JsonDocument.Parse(body).RootElement;
        if (root.GetProperty("type").GetString() != "checkout.session.completed") return null;
        var session = root.GetProperty("data").GetProperty("object");
        var paid = session.GetProperty("payment_status").GetString() == "paid";
        var intent = session.TryGetProperty("payment_intent", out var pi) && pi.ValueKind == JsonValueKind.String ? pi.GetString() : null;
        return new WebhookEvent(session.GetProperty("id").GetString()!, intent, paid);
    }
}
