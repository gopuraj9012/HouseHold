using System.Net;
using System.Net.Http.Json;
using System.Text;
using HouseHold.Application.Payments;
using HouseHold.Domain.Entities;
using HouseHold.Domain.Enums;
using HouseHold.Infrastructure.Payments;
using HouseHold.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using static HouseHold.Server.Controllers.AdminController;
using static HouseHold.Server.Controllers.JobsController;
using static HouseHold.Server.Controllers.PaymentsController;
using static HouseHold.Server.Controllers.ProvidersController;

namespace HouseHold.Tests;

public class PaymentsAdminTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    private static readonly Guid Cleaning = SeedData.Categories[1].Id;

    private async Task<(HttpClient Client, HttpClient Pro, Guid ProId, JobDto Job)> BookedJob(decimal price = 2000)
    {
        var client = await f.SignUp("Client");
        var pro = await f.ApprovedProvider(Cleaning);
        var job = await (await client.Client.PostAsJsonAsync("/api/jobs", new
        {
            categoryId = Cleaning, title = "Sofa clean", description = "Three seater",
            address = new { line1 = "1 Brigade Rd", city = "Bengaluru", latitude = 12.97, longitude = 77.6 },
        })).Read<JobDto>();
        var quote = await (await pro.Client.PostAsJsonAsync($"/api/jobs/{job.Id}/quotes", new { price })).Read<QuoteDto>();
        (await client.Client.PostAsync($"/api/jobs/quotes/{quote.Id}/accept", null)).EnsureSuccessStatusCode();
        return (client.Client, pro.Client, pro.User.Id, job);
    }

    [Fact]
    public async Task Client_pays_for_a_booked_job_and_commission_is_split()
    {
        var (client, pro, _, job) = await BookedJob(2000);

        var checkout = await (await client.PostAsync($"/api/payments/jobs/{job.Id}/checkout", null)).Read<CheckoutDto>();
        Assert.Equal("Simulated", checkout.Gateway); // no Razorpay keys in tests
        Assert.Equal(2000, checkout.Amount);
        Assert.Equal("INR", checkout.Currency);

        var paid = await (await client.PostAsJsonAsync($"/api/payments/{checkout.PaymentId}/confirm", new { })).Read<PaymentDto>();
        Assert.Equal("Succeeded", paid.Status);
        Assert.Equal(200, paid.Commission);
        Assert.Equal(1800, paid.ProviderShare);

        var after = await (await client.GetAsync($"/api/jobs/{job.Id}")).Read<JobDto>();
        Assert.NotNull(after.PaidAt);

        // Paying twice is refused, and confirming again is harmless.
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsync($"/api/payments/jobs/{job.Id}/checkout", null)).StatusCode);
        (await client.PostAsJsonAsync($"/api/payments/{checkout.PaymentId}/confirm", new { })).EnsureSuccessStatusCode();

        // The provider sees the payment as income.
        var income = await (await pro.GetAsync("/api/payments/mine")).Read<List<PaymentDto>>();
        Assert.Contains(income, p => p.Id == checkout.PaymentId && p.ProviderShare == 1800);
    }

    [Fact]
    public async Task Cannot_pay_before_a_quote_is_accepted_or_for_someone_elses_job()
    {
        var client = await f.SignUp("Client");
        var job = await (await client.Client.PostAsJsonAsync("/api/jobs", new
        {
            categoryId = Cleaning, title = "Windows", description = "Six windows",
            address = new { line1 = "2 Church St", city = "Bengaluru" },
        })).Read<JobDto>();
        Assert.Equal(HttpStatusCode.Conflict, (await client.Client.PostAsync($"/api/payments/jobs/{job.Id}/checkout", null)).StatusCode);

        var other = await f.SignUp("Client");
        Assert.Equal(HttpStatusCode.NotFound, (await other.Client.PostAsync($"/api/payments/jobs/{job.Id}/checkout", null)).StatusCode);
    }

    [Fact]
    public async Task Premium_lifts_the_quote_limit_and_ranks_provider_first()
    {
        var pro = await f.ApprovedProvider(Cleaning);
        var info = await (await pro.Client.GetAsync("/api/payments/premium")).Read<PremiumDto>();
        Assert.False(info.IsPremium);
        Assert.Equal(499, info.Price);
        Assert.Equal("INR", info.Currency);

        var checkout = await (await pro.Client.PostAsync("/api/payments/premium/checkout", null)).Read<CheckoutDto>();
        (await pro.Client.PostAsJsonAsync($"/api/payments/{checkout.PaymentId}/confirm", new { })).EnsureSuccessStatusCode();

        var me = await (await pro.Client.GetAsync("/api/providers/me")).Read<ProviderDto>();
        Assert.True(me.IsPremium);
        Assert.True(me.PremiumUntil > DateTime.UtcNow.AddDays(29));

        // Renewing early adds to the end of the current period.
        var renew = await (await pro.Client.PostAsync("/api/payments/premium/checkout", null)).Read<CheckoutDto>();
        (await pro.Client.PostAsJsonAsync($"/api/payments/{renew.PaymentId}/confirm", new { })).EnsureSuccessStatusCode();
        var renewed = await (await pro.Client.GetAsync("/api/providers/me")).Read<ProviderDto>();
        Assert.True(renewed.PremiumUntil > DateTime.UtcNow.AddDays(59));

        var list = await (await f.CreateClient().GetAsync($"/api/providers?categoryId={Cleaning}")).Read<List<ProviderDto>>();
        Assert.True(list[0].IsPremium);
    }

    [Fact]
    public async Task Only_providers_can_buy_premium_and_only_clients_pay_jobs()
    {
        var client = await f.SignUp("Client");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.Client.PostAsync("/api/payments/premium/checkout", null)).StatusCode);
        var (_, pro, _, job) = await BookedJob();
        Assert.Equal(HttpStatusCode.Forbidden, (await pro.PostAsync($"/api/payments/jobs/{job.Id}/checkout", null)).StatusCode);
    }

    [Fact]
    public async Task Stripe_webhook_marks_payment_paid_only_with_a_valid_signature()
    {
        var (client, _, _, job) = await BookedJob(50);
        var paymentId = await AddGatewayPayment(job.Id, PaymentGateway.Stripe, "cs_test_123");

        var body = """{"type":"checkout.session.completed","data":{"object":{"id":"cs_test_123","payment_status":"paid","payment_intent":"pi_1"}}}""";
        var t = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        var forged = new StringContent(body, Encoding.UTF8, "application/json");
        forged.Headers.Add("Stripe-Signature", $"t={t},v1={Signatures.HmacSha256Hex("wrong-secret", $"{t}.{body}")}");
        (await f.CreateClient().PostAsync("/api/payments/webhooks/stripe", forged)).EnsureSuccessStatusCode();
        Assert.Equal(PaymentStatus.Pending, await StatusOf(paymentId));

        var signed = new StringContent(body, Encoding.UTF8, "application/json");
        signed.Headers.Add("Stripe-Signature", $"t={t},v1={Signatures.HmacSha256Hex(ApiFactory.StripeWebhookSecret, $"{t}.{body}")}");
        (await f.CreateClient().PostAsync("/api/payments/webhooks/stripe", signed)).EnsureSuccessStatusCode();
        Assert.Equal(PaymentStatus.Succeeded, await StatusOf(paymentId));

        var after = await (await client.GetAsync($"/api/jobs/{job.Id}")).Read<JobDto>();
        Assert.NotNull(after.PaidAt);
    }

    [Fact]
    public async Task Razorpay_webhook_and_checkout_signature_are_verified()
    {
        var (_, _, _, job) = await BookedJob(700);
        var paymentId = await AddGatewayPayment(job.Id, PaymentGateway.Razorpay, "order_abc");

        var body = """{"event":"payment.captured","payload":{"payment":{"entity":{"id":"pay_1","order_id":"order_abc"}}}}""";
        var bad = new StringContent(body, Encoding.UTF8, "application/json");
        bad.Headers.Add("X-Razorpay-Signature", "deadbeef");
        (await f.CreateClient().PostAsync("/api/payments/webhooks/razorpay", bad)).EnsureSuccessStatusCode();
        Assert.Equal(PaymentStatus.Pending, await StatusOf(paymentId));

        var good = new StringContent(body, Encoding.UTF8, "application/json");
        good.Headers.Add("X-Razorpay-Signature", Signatures.HmacSha256Hex(ApiFactory.RazorpayWebhookSecret, body));
        (await f.CreateClient().PostAsync("/api/payments/webhooks/razorpay", good)).EnsureSuccessStatusCode();
        Assert.Equal(PaymentStatus.Succeeded, await StatusOf(paymentId));

        // The browser-side check: signature is HMAC(order_id|payment_id) with the key secret.
        var gateway = new RazorpayGateway(new HttpClient(), Options.Create(new PaymentOptions
        {
            Razorpay = new RazorpayOptions { KeyId = "rzp_test_x", KeySecret = "secret" },
        }));
        var sig = Signatures.HmacSha256Hex("secret", "order_abc|pay_1");
        Assert.True((await gateway.VerifyAsync(Guid.NewGuid(), "order_abc", new ConfirmPayload("pay_1", "order_abc", sig))).Paid);
        Assert.False((await gateway.VerifyAsync(Guid.NewGuid(), "order_abc", new ConfirmPayload("pay_1", "order_abc", "00"))).Paid);
        Assert.False((await gateway.VerifyAsync(Guid.NewGuid(), "order_abc", new ConfirmPayload("pay_1", "order_other", sig))).Paid);
    }

    [Fact]
    public async Task Admin_endpoints_are_admin_only()
    {
        var client = await f.SignUp("Client");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.Client.GetAsync("/api/admin/stats")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await f.CreateClient().GetAsync("/api/admin/stats")).StatusCode);
        var admin = await f.Admin();
        var stats = await (await admin.GetAsync("/api/admin/stats")).Read<StatsDto>();
        Assert.True(stats.Clients >= 1);
    }

    [Fact]
    public async Task Suspended_user_is_locked_out_immediately_and_can_be_restored()
    {
        var admin = await f.Admin();
        var client = await f.SignUp("Client");
        (await client.Client.GetAsync("/api/auth/me")).EnsureSuccessStatusCode();

        (await admin.PostAsync($"/api/admin/users/{client.User.Id}/suspend", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.Client.GetAsync("/api/jobs/mine")).StatusCode);
        var login = await f.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = client.User.Email, password = "Secret123" });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);

        var users = await (await admin.GetAsync($"/api/admin/users?q={client.User.Email}")).Read<List<UserDto>>();
        Assert.Equal("Suspended", users.Single().Status);

        (await admin.PostAsync($"/api/admin/users/{client.User.Id}/unsuspend", null)).EnsureSuccessStatusCode();
        (await client.Client.GetAsync("/api/jobs/mine")).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Hiding_a_review_removes_it_from_the_rating_and_unhiding_restores_it()
    {
        var admin = await f.Admin();
        var (client, pro, proId, job) = await BookedJob();
        (await pro.PostAsync($"/api/jobs/{job.Id}/complete", null)).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync($"/api/jobs/{job.Id}/review", new { rating = 1, comment = "Rude and late" })).EnsureSuccessStatusCode();
        Assert.Equal(1, (await (await pro.GetAsync("/api/providers/me")).Read<ProviderDto>()).ReviewCount);

        var review = (await (await admin.GetAsync("/api/admin/reviews")).Read<List<AdminReviewDto>>()).Single(r => r.JobId == job.Id);
        (await admin.PostAsync($"/api/admin/reviews/{review.Id}/hide", null)).EnsureSuccessStatusCode();
        var hidden = await (await pro.GetAsync("/api/providers/me")).Read<ProviderDto>();
        Assert.Equal(0, hidden.ReviewCount);
        Assert.Equal(0, hidden.AvgRating);
        Assert.Empty(await (await f.CreateClient().GetAsync($"/api/providers/{proId}/reviews")).Read<List<ReviewDto>>());

        (await admin.PostAsync($"/api/admin/reviews/{review.Id}/unhide", null)).EnsureSuccessStatusCode();
        var restored = await (await pro.GetAsync("/api/providers/me")).Read<ProviderDto>();
        Assert.Equal(1, restored.ReviewCount);
        Assert.Equal(1, restored.AvgRating);
    }

    [Fact]
    public async Task Users_report_content_and_admins_resolve_it()
    {
        var admin = await f.Admin();
        var (client, _, proId, job) = await BookedJob();

        var res = await client.PostAsJsonAsync("/api/reports", new { targetType = "User", targetId = proId, reason = "Asked me to pay outside the app" });
        Assert.Equal(HttpStatusCode.NoContent, res.StatusCode);
        var dup = await client.PostAsJsonAsync("/api/reports", new { targetType = "User", targetId = proId, reason = "Again please" });
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);
        var missing = await client.PostAsJsonAsync("/api/reports", new { targetType = "Job", targetId = Guid.NewGuid(), reason = "Spam job" });
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var open = await (await admin.GetAsync("/api/admin/reports")).Read<List<ReportDto>>();
        var report = open.Single(r => r.TargetId == proId);
        Assert.StartsWith("Provider:", report.TargetSummary);

        (await admin.PostAsJsonAsync($"/api/admin/reports/{report.Id}/resolve", new { note = "Warned the provider" })).EnsureSuccessStatusCode();
        var resolved = await (await admin.GetAsync("/api/admin/reports?status=Resolved")).Read<List<ReportDto>>();
        Assert.Contains(resolved, r => r.Id == report.Id && r.AdminNote == "Warned the provider");
        Assert.DoesNotContain(await (await admin.GetAsync("/api/admin/reports")).Read<List<ReportDto>>(), r => r.Id == report.Id);
    }

    [Fact]
    public async Task Admin_manages_categories_and_cancels_jobs()
    {
        var admin = await f.Admin();
        var created = await (await admin.PostAsJsonAsync("/api/admin/categories", new { name = "Pest Control" })).Read<AdminCategoryDto>();
        Assert.Equal("pest-control", created.Slug);
        Assert.Equal(HttpStatusCode.Conflict, (await admin.PostAsJsonAsync("/api/admin/categories", new { name = "pest control" })).StatusCode);

        var publicList = await (await f.CreateClient().GetAsync("/api/categories")).Read<List<HouseHold.Api.Controllers.CategoriesController.CategoryDto>>();
        Assert.Contains(publicList, c => c.Id == created.Id);

        (await admin.PutAsJsonAsync($"/api/admin/categories/{created.Id}", new { name = "Pest Control", isActive = false })).EnsureSuccessStatusCode();
        publicList = await (await f.CreateClient().GetAsync("/api/categories")).Read<List<HouseHold.Api.Controllers.CategoriesController.CategoryDto>>();
        Assert.DoesNotContain(publicList, c => c.Id == created.Id);

        var (client, _, _, job) = await BookedJob();
        (await admin.PostAsync($"/api/admin/jobs/{job.Id}/cancel", null)).EnsureSuccessStatusCode();
        Assert.Equal("Cancelled", (await (await client.GetAsync($"/api/jobs/{job.Id}")).Read<JobDto>()).Status);
        var jobs = await (await admin.GetAsync("/api/admin/jobs?status=Cancelled")).Read<List<AdminJobDto>>();
        Assert.Contains(jobs, j => j.Id == job.Id);
    }

    private async Task<Guid> AddGatewayPayment(Guid jobId, PaymentGateway gateway, string gatewayRef)
    {
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var job = db.Jobs.Single(j => j.Id == jobId);
        var payment = new Payment
        {
            Purpose = PaymentPurpose.Job, PayerId = job.ClientId, JobId = jobId, ProviderId = job.AssignedProviderId,
            Gateway = gateway, GatewayRef = gatewayRef, Amount = 50, Currency = "INR",
        };
        db.Payments.Add(payment);
        await db.SaveChangesAsync();
        return payment.Id;
    }

    private async Task<PaymentStatus> StatusOf(Guid paymentId)
    {
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return (await db.Payments.FindAsync(paymentId))!.Status;
    }
}
