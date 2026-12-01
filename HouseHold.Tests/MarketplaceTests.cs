using System.Net;
using System.Net.Http.Json;
using HouseHold.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using static HouseHold.Server.Controllers.ConversationsController;
using static HouseHold.Server.Controllers.JobsController;
using static HouseHold.Server.Controllers.ProvidersController;

namespace HouseHold.Tests;

public class MarketplaceTests(ApiFactory f) : IClassFixture<ApiFactory>
{
    private static readonly Guid Cleaning = SeedData.Categories[1].Id;
    private static readonly Guid Repairs = SeedData.Categories[0].Id;

    private static object NewJob(Guid category) => new
    {
        categoryId = category, title = "Deep clean 2BHK", description = "Kitchen and two bathrooms",
        address = new { line1 = "12 MG Road", city = "Bengaluru", postalCode = "560001", latitude = 12.975, longitude = 77.6 },
        preferredDate = "2026-12-10", budgetMin = 1500, budgetMax = 3000,
    };

    [Fact]
    public async Task Full_job_flow_post_quote_accept_chat_complete_review()
    {
        var client = await f.SignUp("Client");
        var pro = await f.ApprovedProvider(Cleaning);
        var rival = await f.ApprovedProvider(Cleaning);

        var job = await (await client.Client.PostAsJsonAsync("/api/jobs", NewJob(Cleaning))).Read<JobDto>();
        Assert.Equal("Open", job.Status);
        Assert.Equal("INR", job.Currency);

        var open = await (await pro.Client.GetAsync("/api/jobs/open")).Read<List<JobDto>>();
        Assert.Contains(open, j => j.Id == job.Id);

        var quote = await (await pro.Client.PostAsJsonAsync($"/api/jobs/{job.Id}/quotes",
            new { price = 2200, message = "Can do it Saturday", availableDate = "2026-12-06" })).Read<QuoteDto>();
        Assert.NotNull(quote.ConversationId);
        await (await rival.Client.PostAsJsonAsync($"/api/jobs/{job.Id}/quotes", new { price = 2500 })).Read<QuoteDto>();

        // A provider can only quote once per job.
        var again = await pro.Client.PostAsJsonAsync($"/api/jobs/{job.Id}/quotes", new { price = 2000 });
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);

        var quotes = await (await client.Client.GetAsync($"/api/jobs/{job.Id}/quotes")).Read<List<QuoteDto>>();
        Assert.Equal(2, quotes.Count);
        Assert.Equal(2200, quotes[0].Price); // cheapest first

        // Reviewing before completion is refused.
        var early = await client.Client.PostAsJsonAsync($"/api/jobs/{job.Id}/review", new { rating = 5 });
        Assert.Equal(HttpStatusCode.Conflict, early.StatusCode);

        (await client.Client.PostAsync($"/api/jobs/quotes/{quote.Id}/accept", null)).EnsureSuccessStatusCode();
        var booked = await (await client.Client.GetAsync($"/api/jobs/{job.Id}")).Read<JobDto>();
        Assert.Equal("Booked", booked.Status);
        Assert.Equal(pro.User.Id, booked.AssignedProviderId);

        var rivalQuotes = await (await rival.Client.GetAsync("/api/jobs/quotes/mine")).Read<List<QuoteDto>>();
        Assert.Equal("Declined", rivalQuotes.Single().Status);

        // Chat: the quote message opened the conversation; both sides see new messages.
        var convs = await (await client.Client.GetAsync("/api/conversations")).Read<List<ConversationDto>>();
        var conv = convs.Single(c => c.Id == quote.ConversationId);
        Assert.Equal(1, conv.Unread);
        await (await client.Client.PostAsJsonAsync($"/api/conversations/{conv.Id}/messages", new { body = "Great, see you then" })).Read<MessageDto>();
        var msgs = await (await pro.Client.GetAsync($"/api/conversations/{conv.Id}/messages")).Read<List<MessageDto>>();
        Assert.Equal(["Can do it Saturday", "Great, see you then"], msgs.Select(m => m.Body));

        // Strangers can't read the conversation.
        var outsider = await f.SignUp("Client");
        Assert.Equal(HttpStatusCode.NotFound, (await outsider.Client.GetAsync($"/api/conversations/{conv.Id}/messages")).StatusCode);

        // Only the assigned provider can complete.
        Assert.Equal(HttpStatusCode.NotFound, (await rival.Client.PostAsync($"/api/jobs/{job.Id}/complete", null)).StatusCode);
        (await pro.Client.PostAsync($"/api/jobs/{job.Id}/complete", null)).EnsureSuccessStatusCode();

        (await client.Client.PostAsJsonAsync($"/api/jobs/{job.Id}/review", new { rating = 4, comment = "Spotless" })).EnsureSuccessStatusCode();
        var twice = await client.Client.PostAsJsonAsync($"/api/jobs/{job.Id}/review", new { rating = 1 });
        Assert.Equal(HttpStatusCode.Conflict, twice.StatusCode);

        var profile = await (await client.Client.GetAsync($"/api/providers/{pro.User.Id}")).Read<ProviderDto>();
        Assert.Equal(4m, profile.AvgRating);
        Assert.Equal(1, profile.ReviewCount);
        var reviews = await (await client.Client.GetAsync($"/api/providers/{pro.User.Id}/reviews")).Read<List<ReviewDto>>();
        Assert.Equal("Spotless", reviews.Single().Comment);
    }

    [Fact]
    public async Task Pending_provider_cannot_browse_or_quote()
    {
        var client = await f.SignUp("Client");
        var job = await (await client.Client.PostAsJsonAsync("/api/jobs", NewJob(Cleaning))).Read<JobDto>();
        var pending = await f.SignUp("Provider");
        Assert.Equal(HttpStatusCode.Forbidden, (await pending.Client.GetAsync("/api/jobs/open")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await pending.Client.PostAsJsonAsync($"/api/jobs/{job.Id}/quotes", new { price = 100 })).StatusCode);
    }

    [Fact]
    public async Task Providers_only_see_open_jobs_in_their_categories()
    {
        var client = await f.SignUp("Client");
        var repairsJob = await (await client.Client.PostAsJsonAsync("/api/jobs", NewJob(Repairs))).Read<JobDto>();
        var cleaner = await f.ApprovedProvider(Cleaning);
        var open = await (await cleaner.Client.GetAsync("/api/jobs/open")).Read<List<JobDto>>();
        Assert.DoesNotContain(open, j => j.Id == repairsJob.Id);
    }

    [Fact]
    public async Task Street_address_is_hidden_until_booked()
    {
        var client = await f.SignUp("Client");
        var job = await (await client.Client.PostAsJsonAsync("/api/jobs", NewJob(Cleaning))).Read<JobDto>();
        var pro = await f.ApprovedProvider(Cleaning);
        var seen = await (await pro.Client.GetAsync($"/api/jobs/{job.Id}")).Read<JobDto>();
        Assert.Null(seen.AddressLine);
        Assert.Equal("Bengaluru", seen.City);
    }

    [Fact]
    public async Task Clients_cannot_post_quotes_and_providers_cannot_post_jobs()
    {
        var client = await f.SignUp("Client");
        var pro = await f.ApprovedProvider(Cleaning);
        Assert.Equal(HttpStatusCode.Forbidden, (await pro.Client.PostAsJsonAsync("/api/jobs", NewJob(Cleaning))).StatusCode);
        var job = await (await client.Client.PostAsJsonAsync("/api/jobs", NewJob(Cleaning))).Read<JobDto>();
        Assert.Equal(HttpStatusCode.Forbidden, (await client.Client.PostAsJsonAsync($"/api/jobs/{job.Id}/quotes", new { price = 1 })).StatusCode);
    }

    [Fact]
    public async Task Free_providers_hit_the_monthly_quote_limit()
    {
        using var limited = new ApiFactory { FreeQuotesPerMonth = 1 };
        var client = await limited.SignUp("Client");
        var pro = await limited.ApprovedProvider(Cleaning);
        var a = await (await client.Client.PostAsJsonAsync("/api/jobs", NewJob(Cleaning))).Read<JobDto>();
        var b = await (await client.Client.PostAsJsonAsync("/api/jobs", NewJob(Cleaning))).Read<JobDto>();
        (await pro.Client.PostAsJsonAsync($"/api/jobs/{a.Id}/quotes", new { price = 100 })).EnsureSuccessStatusCode();
        var over = await pro.Client.PostAsJsonAsync($"/api/jobs/{b.Id}/quotes", new { price = 100 });
        Assert.Equal(HttpStatusCode.PaymentRequired, over.StatusCode);
    }

    [Fact]
    public async Task Provider_search_filters_by_category()
    {
        var anon = f.CreateClient();
        var landscaper = await f.ApprovedProvider(SeedData.Categories[3].Id);
        var list = await (await anon.GetAsync($"/api/providers?categoryId={SeedData.Categories[3].Id}")).Read<List<ProviderDto>>();
        Assert.Contains(list, p => p.Id == landscaper.User.Id);
        Assert.All(list, p => Assert.Contains(p.Categories, c => c.Id == SeedData.Categories[3].Id));
    }
}
