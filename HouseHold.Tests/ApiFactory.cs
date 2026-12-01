using HouseHold.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace HouseHold.Tests;

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _db = $"tests-{Guid.NewGuid()}";

    public int FreeQuotesPerMonth { get; init; } = 10;
    public const string RazorpayWebhookSecret = "rzp-webhook-test-secret";
    public const string StripeWebhookSecret = "whsec_test_secret";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:Key", "test-key-0123456789abcdef0123456789abcdef");
        builder.UseSetting("ConnectionStrings:Default", "Server=unused");
        builder.UseSetting("Marketplace:FreeQuotesPerMonth", FreeQuotesPerMonth.ToString());
        builder.UseSetting("Payments:AllowSimulated", "true");
        builder.UseSetting("Payments:Razorpay:WebhookSecret", RazorpayWebhookSecret);
        builder.UseSetting("Payments:Stripe:WebhookSecret", StripeWebhookSecret);
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();
            services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(_db));
            using var scope = services.BuildServiceProvider().CreateScope();
            scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreated();
        });
    }
}

internal static class ServiceCollectionExtensions
{
    public static void RemoveAll<T>(this IServiceCollection services)
    {
        foreach (var d in services.Where(d => d.ServiceType == typeof(T)).ToList()) services.Remove(d);
    }
}
