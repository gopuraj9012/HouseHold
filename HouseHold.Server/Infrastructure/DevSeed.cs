using HouseHold.Domain.Entities;
using HouseHold.Domain.Enums;
using HouseHold.Infrastructure.Identity;
using HouseHold.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace HouseHold.Server.Infrastructure;

/// <summary>
/// Creates demo accounts when "Seed:DemoAccounts" is true (Development only by default):
/// an admin, an approved provider in every category, and a client. Safe to run repeatedly.
/// </summary>
public static class DevSeed
{
    public const string AdminEmail = "admin@household.local";
    public const string ProviderEmail = "provider@household.local";
    public const string ClientEmail = "client@household.local";

    public static async Task RunAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        if (!config.GetValue<bool>("Seed:DemoAccounts")) return;
        var password = config["Seed:DemoPassword"];
        if (string.IsNullOrWhiteSpace(password)) return;

        using var scope = services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var admin = await Ensure(users, AdminEmail, "Demo Admin", UserRole.Admin, password);
        var provider = await Ensure(users, ProviderEmail, "Demo Provider", UserRole.Provider, password);
        var client = await Ensure(users, ClientEmail, "Demo Client", UserRole.Client, password);

        if (provider is not null && !await db.ProviderProfiles.AnyAsync(p => p.UserId == provider.Id))
        {
            var profile = new ProviderProfile
            {
                UserId = provider.Id, FullName = provider.FullName, ApprovalStatus = ApprovalStatus.Approved,
                Bio = "Demo provider for local testing.", YearsOfExperience = 5, ServiceRadiusKm = 50,
                Location = Geo.Point(12.9716, 77.5946), // Bengaluru
            };
            foreach (var c in await db.Categories.Select(c => c.Id).ToListAsync())
                profile.Categories.Add(new ProviderCategory { ProviderId = provider.Id, CategoryId = c });
            db.ProviderProfiles.Add(profile);
        }
        if (client is not null && !await db.ClientProfiles.AnyAsync(p => p.UserId == client.Id))
            db.ClientProfiles.Add(new ClientProfile { UserId = client.Id, FullName = client.FullName });
        await db.SaveChangesAsync();

        if (admin is not null) logger.LogInformation("Demo accounts ready: {Admin}, {Provider}, {Client}", AdminEmail, ProviderEmail, ClientEmail);
    }

    private static async Task<AppUser?> Ensure(UserManager<AppUser> users, string email, string name, UserRole role, string password)
    {
        var user = await users.FindByEmailAsync(email);
        if (user is not null) return user;
        user = new AppUser { Id = Guid.NewGuid(), Email = email, UserName = email, FullName = name, Role = role, CountryCode = "IN", EmailConfirmed = true };
        var result = await users.CreateAsync(user, password);
        return result.Succeeded ? user : null;
    }
}
