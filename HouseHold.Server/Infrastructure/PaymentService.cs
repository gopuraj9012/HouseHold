using HouseHold.Application.Payments;
using HouseHold.Domain.Entities;
using HouseHold.Domain.Enums;
using HouseHold.Infrastructure.Persistence;
using HouseHold.Server.Hubs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HouseHold.Server.Infrastructure;

/// <summary>Applies the effects of a successful payment exactly once.</summary>
public class PaymentService(AppDbContext db, IHubContext<ChatHub> hub, IConfiguration config, TimeProvider clock)
{
    public int PremiumDays => config.GetValue("Marketplace:Premium:Days", 30);

    public async Task MarkPaidAsync(Payment payment, string? gatewayPaymentId, CancellationToken ct = default)
    {
        if (payment.Status == PaymentStatus.Succeeded) return; // webhooks and the browser can both confirm
        var now = clock.GetUtcNow().UtcDateTime;
        payment.Status = PaymentStatus.Succeeded;
        payment.GatewayPaymentId = gatewayPaymentId;
        payment.PaidAt = now;
        payment.FailureReason = null;

        var notify = new List<Guid> { payment.PayerId };
        switch (payment.Purpose)
        {
            case PaymentPurpose.Job when payment.JobId is { } jobId:
                var job = await db.Jobs.FirstAsync(j => j.Id == jobId, ct);
                job.PaidAt ??= now;
                if (job.AssignedProviderId is { } pid) notify.Add(pid);
                break;

            case PaymentPurpose.Premium when payment.ProviderId is { } providerId:
                var provider = await db.ProviderProfiles.FirstAsync(p => p.UserId == providerId, ct);
                var start = provider.PremiumUntil > now ? provider.PremiumUntil.Value : now;
                provider.PremiumUntil = start.AddDays(PremiumDays);
                provider.IsPremium = true;
                db.Subscriptions.Add(new Subscription
                {
                    ProviderId = providerId, Plan = SubscriptionPlan.Premium, Gateway = payment.Gateway,
                    GatewaySubscriptionId = payment.GatewayPaymentId, Status = SubscriptionStatus.Active,
                    CurrentPeriodEnd = provider.PremiumUntil.Value,
                });
                break;
        }
        await db.SaveChangesAsync(ct);

        if (payment.JobId is { } jid)
            await hub.Clients.Users(notify.Select(u => u.ToString()).ToList()).SendAsync("jobUpdated", new { jobId = jid }, ct);
    }

    public (decimal Price, string Currency) PremiumPrice(string countryCode) =>
        string.Equals(countryCode, "IN", StringComparison.OrdinalIgnoreCase)
            ? (config.GetValue("Marketplace:Premium:PriceInr", 499m), "INR")
            : (config.GetValue("Marketplace:Premium:PriceUsd", 9m), "USD");

    public decimal CommissionPercent => config.GetValue("Marketplace:CommissionPercent", 10m);
}

/// <summary>Turns Premium off once its paid period has ended. Runs hourly.</summary>
public class PremiumExpiryService(IServiceScopeFactory scopes, TimeProvider clock, ILogger<PremiumExpiryService> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1), clock);
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var now = clock.GetUtcNow().UtcDateTime;
                var expired = await db.ProviderProfiles.Where(p => p.IsPremium && p.PremiumUntil < now).ToListAsync(ct);
                foreach (var p in expired) p.IsPremium = false;
                var subs = await db.Subscriptions.Where(s => s.Status == SubscriptionStatus.Active && s.CurrentPeriodEnd < now).ToListAsync(ct);
                foreach (var s in subs) s.Status = SubscriptionStatus.Cancelled;
                if (expired.Count + subs.Count > 0) await db.SaveChangesAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "Premium expiry check failed");
            }
        } while (await timer.WaitForNextTickAsync(ct));
    }
}
