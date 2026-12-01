using HouseHold.Application.Auth;
using HouseHold.Application.Payments;
using HouseHold.Infrastructure.Identity;
using HouseHold.Infrastructure.Payments;
using HouseHold.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HouseHold.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(o => o.UseSqlServer(
            config.GetConnectionString("Default"),
            sql => sql.UseNetTopologySuite()));

        services.AddIdentityCore<AppUser>(o =>
            {
                o.User.RequireUniqueEmail = true;
                o.Password.RequiredLength = 8;
                o.Password.RequireNonAlphanumeric = false;
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>();

        services.Configure<JwtOptions>(config.GetSection(JwtOptions.Section));
        services.AddSingleton<ITokenService, TokenService>();

        services.Configure<PaymentOptions>(config.GetSection(PaymentOptions.Section));
        services.AddSingleton(TimeProvider.System);
        services.AddHttpClient<RazorpayGateway>(c => c.Timeout = TimeSpan.FromSeconds(30));
        services.AddHttpClient<StripeGateway>(c => c.Timeout = TimeSpan.FromSeconds(30));
        services.AddTransient<IPaymentGateway>(sp => sp.GetRequiredService<RazorpayGateway>());
        services.AddTransient<IPaymentGateway>(sp => sp.GetRequiredService<StripeGateway>());
        services.AddTransient<IPaymentGateway, SimulatedGateway>();
        services.AddTransient<IPaymentGatewayResolver, PaymentGatewayResolver>();
        return services;
    }
}
