using HouseHold.Application.Payments;
using HouseHold.Domain.Entities;
using HouseHold.Domain.Enums;
using HouseHold.Infrastructure.Identity;
using HouseHold.Infrastructure.Payments;
using HouseHold.Infrastructure.Persistence;
using HouseHold.Server.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HouseHold.Server.Controllers;

[Authorize]
[Route("api/payments")]
public class PaymentsController(
    AppDbContext db, IPaymentGatewayResolver gateways, PaymentService payments, UserManager<AppUser> users,
    IConfiguration config, ILogger<PaymentsController> log) : ApiControllerBase
{
    public record CheckoutDto(
        Guid PaymentId, string Gateway, decimal Amount, string Currency, string Description,
        string? RedirectUrl, RazorpayCheckout? Razorpay);

    public record RazorpayCheckout(string KeyId, string OrderId, long Amount, string Currency, string Name, string Email);

    public record PaymentDto(
        Guid Id, string Purpose, Guid? JobId, string? JobTitle, string Gateway, decimal Amount, string Currency,
        decimal Commission, decimal ProviderShare, string Status, DateTime CreatedAt, DateTime? PaidAt);

    public record PremiumDto(bool IsPremium, DateTime? PremiumUntil, decimal Price, string Currency, int Days, int FreeQuotesPerMonth);

    [Authorize(Roles = "Client")]
    [HttpPost("jobs/{jobId:guid}/checkout")]
    public async Task<ActionResult<CheckoutDto>> JobCheckout(Guid jobId, CancellationToken ct)
    {
        var job = await db.Jobs.FirstOrDefaultAsync(j => j.Id == jobId && j.ClientId == UserId, ct);
        if (job is null) return NotFound();
        if (job.PaidAt is not null) return Problem(409, "This job is already paid.");
        if (job.Status is not (JobStatus.Booked or JobStatus.InProgress or JobStatus.Completed) || job.AssignedProviderId is null)
            return Problem(409, "Accept a quote before paying.");
        var quote = await db.Quotes.FirstAsync(q => q.JobId == jobId && q.Status == QuoteStatus.Accepted, ct);

        var commission = Math.Round(quote.Price * payments.CommissionPercent / 100m, 2);
        var payment = new Payment
        {
            Purpose = PaymentPurpose.Job, PayerId = UserId, JobId = jobId, QuoteId = quote.Id, ProviderId = quote.ProviderId,
            Amount = quote.Price, Currency = quote.Currency, Commission = commission, ProviderShare = quote.Price - commission,
        };
        return await StartCheckout(payment, $"HouseHold: {job.Title}", ct);
    }

    [Authorize(Roles = "Provider")]
    [HttpGet("premium")]
    public async Task<PremiumDto> Premium()
    {
        var p = await db.ProviderProfiles.AsNoTracking().FirstAsync(x => x.UserId == UserId);
        var (price, currency) = payments.PremiumPrice(Country);
        return new PremiumDto(p.IsPremium, p.PremiumUntil, price, currency, payments.PremiumDays,
            config.GetValue("Marketplace:FreeQuotesPerMonth", 10));
    }

    [Authorize(Roles = "Provider")]
    [HttpPost("premium/checkout")]
    public async Task<ActionResult<CheckoutDto>> PremiumCheckout(CancellationToken ct)
    {
        var (price, currency) = payments.PremiumPrice(Country);
        var payment = new Payment
        {
            Purpose = PaymentPurpose.Premium, PayerId = UserId, ProviderId = UserId,
            Amount = price, Currency = currency, Commission = price, ProviderShare = 0,
        };
        return await StartCheckout(payment, $"HouseHold Premium ({payments.PremiumDays} days)", ct);
    }

    public record ConfirmRequest(string? RazorpayPaymentId, string? RazorpayOrderId, string? RazorpaySignature);

    /// <summary>The browser calls this after paying. We verify with the gateway before trusting it.</summary>
    [HttpPost("{id:guid}/confirm")]
    public async Task<ActionResult<PaymentDto>> Confirm(Guid id, ConfirmRequest req, CancellationToken ct)
    {
        var payment = await db.Payments.FirstOrDefaultAsync(p => p.Id == id && p.PayerId == UserId, ct);
        if (payment is null) return NotFound();
        if (payment.Status != PaymentStatus.Succeeded)
        {
            var result = await gateways.Get(payment.Gateway).VerifyAsync(
                payment.Id, payment.GatewayRef ?? "", new ConfirmPayload(req.RazorpayPaymentId, req.RazorpayOrderId, req.RazorpaySignature), ct);
            if (!result.Paid)
            {
                payment.FailureReason = result.Error;
                await db.SaveChangesAsync(ct);
                return Problem(402, result.Error ?? "Payment was not completed.");
            }
            await payments.MarkPaidAsync(payment, result.GatewayPaymentId, ct);
        }
        return (await Project(db.Payments.Where(p => p.Id == id))).Single();
    }

    [HttpGet("mine")]
    public Task<List<PaymentDto>> Mine()
    {
        var uid = UserId;
        return Project(db.Payments.Where(p => p.PayerId == uid || (p.ProviderId == uid && p.Purpose == PaymentPurpose.Job && p.Status == PaymentStatus.Succeeded))
            .OrderByDescending(p => p.CreatedAt));
    }

    [AllowAnonymous]
    [HttpPost("webhooks/{gateway}")]
    public async Task<IActionResult> Webhook(string gateway, CancellationToken ct)
    {
        if (!Enum.TryParse<PaymentGateway>(gateway, true, out var g) || g == PaymentGateway.Simulated) return NotFound();
        using var reader = new StreamReader(Request.Body);
        var body = await reader.ReadToEndAsync(ct);
        var headers = Request.Headers.ToDictionary(h => h.Key, h => h.Value.ToString(), StringComparer.OrdinalIgnoreCase);

        var evt = gateways.Get(g).ParseWebhook(body, headers);
        if (evt is null) return Ok(); // unsigned, wrong secret or an event we ignore: acknowledge and do nothing
        var payment = await db.Payments.FirstOrDefaultAsync(p => p.Gateway == g && p.GatewayRef == evt.GatewayRef, ct);
        if (payment is null) { log.LogWarning("{Gateway} webhook for unknown ref {Ref}", g, evt.GatewayRef); return Ok(); }
        if (evt.Paid) await payments.MarkPaidAsync(payment, evt.GatewayPaymentId, ct);
        return Ok();
    }

    private string Country => User.FindFirst("country")?.Value ?? "IN";

    private async Task<ActionResult<CheckoutDto>> StartCheckout(Payment payment, string description, CancellationToken ct)
    {
        var gateway = gateways.ForCountry(Country);
        if (gateway is null) return Problem(503, "Payments are not set up yet. Please try again later.");
        var user = await users.FindByIdAsync(UserId.ToString());

        payment.Gateway = gateway.Gateway;
        db.Payments.Add(payment);
        await db.SaveChangesAsync(ct);

        var origin = AppOrigin();
        var returnPath = payment.JobId is { } jid ? $"/jobs/{jid}" : "/premium";
        CheckoutSession session;
        try
        {
            session = await gateway.CreateCheckoutAsync(new CheckoutRequest(
                payment.Id, payment.Amount, payment.Currency, description, user!.Email!, user.FullName,
                $"{origin}{returnPath}?paymentId={payment.Id}", $"{origin}{returnPath}?cancelled=1"), ct);
        }
        catch (PaymentGatewayException ex)
        {
            log.LogError(ex, "Checkout failed");
            payment.Status = PaymentStatus.Failed;
            payment.FailureReason = "Could not start checkout.";
            await db.SaveChangesAsync(ct);
            return Problem(502, "The payment provider is not responding. Please try again.");
        }
        payment.GatewayRef = session.GatewayRef;
        await db.SaveChangesAsync(ct);

        var razorpay = gateway.Gateway == PaymentGateway.Razorpay
            ? new RazorpayCheckout(session.PublicKey!, session.GatewayRef, session.AmountMinor!.Value, payment.Currency, user!.FullName, user.Email!)
            : null;
        return new CheckoutDto(payment.Id, gateway.Gateway.ToString(), payment.Amount, payment.Currency, description, session.RedirectUrl, razorpay);
    }

    /// <summary>Where the browser app lives, for Stripe's return links.</summary>
    private string AppOrigin()
    {
        var configured = config["App:PublicUrl"];
        if (!string.IsNullOrWhiteSpace(configured)) return configured.TrimEnd('/');
        var origin = Request.Headers.Origin.ToString();
        return string.IsNullOrEmpty(origin) ? $"{Request.Scheme}://{Request.Host}" : origin;
    }

    private Task<List<PaymentDto>> Project(IQueryable<Payment> q) =>
        q.AsNoTracking().Select(p => new PaymentDto(
            p.Id, p.Purpose.ToString(), p.JobId, db.Jobs.Where(j => j.Id == p.JobId).Select(j => j.Title).FirstOrDefault(),
            p.Gateway.ToString(), p.Amount, p.Currency, p.Commission, p.ProviderShare, p.Status.ToString(), p.CreatedAt, p.PaidAt))
        .ToListAsync();
}
