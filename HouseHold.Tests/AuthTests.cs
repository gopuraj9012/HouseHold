using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HouseHold.Application.Auth;
using HouseHold.Application.Payments;
using HouseHold.Domain.Enums;

namespace HouseHold.Tests;

public class AuthTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private static object Register(string email, string role, string country = "IN") => new
    {
        email, password = "Secret123", fullName = "Test User", countryCode = country, role,
    };

    [Theory]
    [InlineData("Client")]
    [InlineData("Provider")]
    public async Task Register_then_me_returns_the_user(string role)
    {
        var res = await _client.PostAsJsonAsync("/api/auth/register", Register($"{role}-{Guid.NewGuid():N}@example.com", role));
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.Equal(role, auth!.User.Role);

        var req = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var me = await _client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    }

    [Fact]
    public async Task Admin_cannot_self_register()
    {
        var res = await _client.PostAsJsonAsync("/api/auth/register", Register("admin@example.com", "Admin"));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Duplicate_email_is_rejected()
    {
        var body = Register("dupe@example.com", "Client");
        (await _client.PostAsJsonAsync("/api/auth/register", body)).EnsureSuccessStatusCode();
        var again = await _client.PostAsJsonAsync("/api/auth/register", body);
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Fact]
    public async Task Wrong_password_is_unauthorized()
    {
        (await _client.PostAsJsonAsync("/api/auth/register", Register("login@example.com", "Client"))).EnsureSuccessStatusCode();
        var res = await _client.PostAsJsonAsync("/api/auth/login", new { email = "login@example.com", password = "nope-nope" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Me_without_token_is_unauthorized()
    {
        var res = await _client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Categories_are_seeded()
    {
        var cats = await _client.GetFromJsonAsync<List<object>>("/api/categories");
        Assert.Equal(5, cats!.Count);
    }

    [Theory]
    [InlineData("IN", PaymentGateway.Razorpay)]
    [InlineData("in", PaymentGateway.Razorpay)]
    [InlineData("US", PaymentGateway.Stripe)]
    [InlineData("GB", PaymentGateway.Stripe)]
    public void Gateway_is_chosen_by_country(string country, PaymentGateway expected) =>
        Assert.Equal(expected, GatewaySelector.ForCountry(country));
}
