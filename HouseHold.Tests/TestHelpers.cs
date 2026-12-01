using System.Net.Http.Headers;
using System.Net.Http.Json;
using HouseHold.Application.Auth;
using HouseHold.Domain.Enums;
using HouseHold.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace HouseHold.Tests;

public static class TestHelpers
{
    public static async Task<(HttpClient Client, UserSummary User)> SignUp(this ApiFactory f, string role, string country = "IN")
    {
        var http = f.CreateClient();
        var res = await http.PostAsJsonAsync("/api/auth/register", new
        {
            email = $"{role.ToLower()}-{Guid.NewGuid():N}@example.com", password = "Secret123",
            fullName = $"Test {role}", countryCode = country, role,
        });
        res.EnsureSuccessStatusCode();
        var auth = (await res.Content.ReadFromJsonAsync<AuthResponse>())!;
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return (http, auth.User);
    }

    public static async Task<(HttpClient Client, UserSummary User)> ApprovedProvider(this ApiFactory f, params Guid[] categoryIds)
    {
        var p = await f.SignUp("Provider");
        (await p.Client.PutAsJsonAsync("/api/providers/me", new
        {
            bio = "Fixes things", yearsOfExperience = 3, serviceRadiusKm = 20, latitude = 12.97, longitude = 77.59,
            categoryIds,
        })).EnsureSuccessStatusCode();
        using var scope = f.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        (await db.ProviderProfiles.FindAsync(p.User.Id))!.ApprovalStatus = ApprovalStatus.Approved;
        await db.SaveChangesAsync();
        return p;
    }

    /// <summary>Signs up a user, promotes them to admin in the database and signs in again for an admin token.</summary>
    public static async Task<HttpClient> Admin(this ApiFactory f)
    {
        var email = $"admin-{Guid.NewGuid():N}@example.com";
        var http = f.CreateClient();
        (await http.PostAsJsonAsync("/api/auth/register", new
        {
            email, password = "Secret123", fullName = "Test Admin", countryCode = "IN", role = "Client",
        })).EnsureSuccessStatusCode();
        using (var scope = f.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Users.Single(u => u.Email == email).Role = UserRole.Admin;
            await db.SaveChangesAsync();
        }
        var auth = await (await http.PostAsJsonAsync("/api/auth/login", new { email, password = "Secret123" })).Read<AuthResponse>();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return http;
    }

    public static async Task<T> Read<T>(this HttpResponseMessage res)
    {
        if (!res.IsSuccessStatusCode)
            throw new Xunit.Sdk.XunitException($"{(int)res.StatusCode}: {await res.Content.ReadAsStringAsync()}");
        return (await res.Content.ReadFromJsonAsync<T>())!;
    }
}
