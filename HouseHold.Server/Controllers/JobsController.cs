using System.ComponentModel.DataAnnotations;
using HouseHold.Domain.Entities;
using HouseHold.Domain.Enums;
using HouseHold.Infrastructure.Persistence;
using HouseHold.Server.Hubs;
using HouseHold.Server.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HouseHold.Server.Controllers;

[Authorize]
[Route("api/jobs")]
public class JobsController(AppDbContext db, IHubContext<ChatHub> hub, IConfiguration config) : ApiControllerBase
{
    public record AddressInput(
        [Required, MaxLength(200)] string Line1,
        [Required, MaxLength(100)] string City,
        [MaxLength(20)] string? PostalCode,
        [Range(-90, 90)] double? Latitude,
        [Range(-180, 180)] double? Longitude);

    public record CreateJobRequest(
        [Required] Guid CategoryId,
        [Required, MaxLength(150)] string Title,
        [Required, MaxLength(4000)] string Description,
        [Required] AddressInput Address,
        DateOnly? PreferredDate,
        [Range(0, 10_000_000)] decimal? BudgetMin,
        [Range(0, 10_000_000)] decimal? BudgetMax);

    public record JobDto(
        Guid Id, Guid ClientId, string ClientName, Guid CategoryId, string CategoryName, string Title, string Description,
        string City, string? AddressLine, double? Latitude, double? Longitude, DateOnly? PreferredDate,
        decimal? BudgetMin, decimal? BudgetMax, string Currency, string Status, Guid? AssignedProviderId,
        int QuoteCount, bool HasReview, DateTime CreatedAt, double? DistanceKm, QuoteDto? MyQuote,
        DateTime? PaidAt, Guid? ReviewId);

    public record QuoteDto(
        Guid Id, Guid JobId, Guid ProviderId, string ProviderName, decimal ProviderRating, int ProviderReviewCount,
        bool ProviderIsPremium, decimal Price, string Currency, string? Message, DateOnly? AvailableDate, string Status,
        Guid? ConversationId, DateTime CreatedAt, string? JobTitle);

    public record CreateQuoteRequest(
        [Range(1, 10_000_000)] decimal Price,
        [MaxLength(1000)] string? Message,
        DateOnly? AvailableDate);

    public record ReviewRequest([Range(1, 5)] int Rating, [MaxLength(2000)] string? Comment);

    // ---------- Client ----------

    [Authorize(Roles = "Client")]
    [HttpPost]
    public async Task<ActionResult<JobDto>> Create(CreateJobRequest req)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == req.CategoryId && c.IsActive))
            return Problem(400, "Choose a valid category.");
        if (req.BudgetMin > req.BudgetMax) return Problem(400, "Budget minimum is above the maximum.");

        var country = User.FindFirst("country")?.Value ?? "IN";
        var address = new Address
        {
            UserId = UserId,
            Line1 = req.Address.Line1.Trim(),
            City = req.Address.City.Trim(),
            PostalCode = req.Address.PostalCode?.Trim() ?? "",
            CountryCode = country,
            Location = Geo.Point(req.Address.Latitude, req.Address.Longitude),
        };
        var job = new Job
        {
            ClientId = UserId,
            CategoryId = req.CategoryId,
            Title = req.Title.Trim(),
            Description = req.Description.Trim(),
            Address = address,
            PreferredDate = req.PreferredDate,
            BudgetMin = req.BudgetMin,
            BudgetMax = req.BudgetMax,
            Currency = CurrencyFor(country),
        };
        db.Jobs.Add(job);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = job.Id }, (await Project(db.Jobs.Where(j => j.Id == job.Id), null)).Single());
    }

    [Authorize(Roles = "Client")]
    [HttpGet("mine")]
    public Task<List<JobDto>> Mine() =>
        Project(db.Jobs.Where(j => j.ClientId == UserId).OrderByDescending(j => j.CreatedAt), null);

    [Authorize(Roles = "Client")]
    [HttpPost("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var job = await db.Jobs.Include(j => j.Quotes).FirstOrDefaultAsync(j => j.Id == id && j.ClientId == UserId);
        if (job is null) return NotFound();
        if (job.Status is not (JobStatus.Open or JobStatus.Booked)) return Problem(409, "Only open or booked jobs can be cancelled.");
        job.Status = JobStatus.Cancelled;
        foreach (var q in job.Quotes.Where(q => q.Status == QuoteStatus.Sent)) q.Status = QuoteStatus.Declined;
        await db.SaveChangesAsync();
        await Notify(job.Quotes.Select(q => q.ProviderId), "jobUpdated", job.Id);
        return NoContent();
    }

    [Authorize(Roles = "Client")]
    [HttpGet("{id:guid}/quotes")]
    public async Task<ActionResult<List<QuoteDto>>> Quotes(Guid id)
    {
        if (!await db.Jobs.AnyAsync(j => j.Id == id && j.ClientId == UserId)) return NotFound();
        return await ProjectQuotes(db.Quotes.Where(q => q.JobId == id && q.Status != QuoteStatus.Withdrawn)
            .OrderBy(q => q.Price));
    }

    [Authorize(Roles = "Client")]
    [HttpPost("quotes/{quoteId:guid}/accept")]
    public async Task<IActionResult> Accept(Guid quoteId)
    {
        var quote = await db.Quotes.Include(q => q.Job!).ThenInclude(j => j.Quotes).FirstOrDefaultAsync(q => q.Id == quoteId);
        if (quote?.Job is null || quote.Job.ClientId != UserId) return NotFound();
        if (quote.Job.Status != JobStatus.Open || quote.Status != QuoteStatus.Sent)
            return Problem(409, "This quote can no longer be accepted.");

        quote.Status = QuoteStatus.Accepted;
        quote.Job.Status = JobStatus.Booked;
        quote.Job.AssignedProviderId = quote.ProviderId;
        foreach (var other in quote.Job.Quotes.Where(q => q.Id != quote.Id && q.Status == QuoteStatus.Sent))
            other.Status = QuoteStatus.Declined;
        await db.SaveChangesAsync();

        await Notify(quote.Job.Quotes.Select(q => q.ProviderId), "jobUpdated", quote.JobId);
        return NoContent();
    }

    [Authorize(Roles = "Client")]
    [HttpPost("{id:guid}/review")]
    public async Task<IActionResult> Review(Guid id, ReviewRequest req)
    {
        var job = await db.Jobs.FirstOrDefaultAsync(j => j.Id == id && j.ClientId == UserId);
        if (job is null) return NotFound();
        if (job.Status != JobStatus.Completed || job.AssignedProviderId is null)
            return Problem(409, "You can review a provider once the job is completed.");
        if (await db.Reviews.AnyAsync(r => r.JobId == id)) return Problem(409, "You have already reviewed this job.");

        var provider = await db.ProviderProfiles.FindAsync(job.AssignedProviderId.Value);
        if (provider is null) return NotFound();
        db.Reviews.Add(new Review
        {
            JobId = id, ProviderId = provider.UserId, ClientId = UserId, Rating = req.Rating, Comment = req.Comment?.Trim(),
        });
        provider.AvgRating = Math.Round((provider.AvgRating * provider.ReviewCount + req.Rating) / (provider.ReviewCount + 1), 2);
        provider.ReviewCount += 1;
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ---------- Provider ----------

    /// <summary>Open jobs in the provider's categories and service area (or the given filters).</summary>
    [Authorize(Roles = "Provider")]
    [HttpGet("open")]
    public async Task<ActionResult<List<JobDto>>> Open(Guid? categoryId, double? lat, double? lng, int? radiusKm)
    {
        var me = await db.ProviderProfiles.Include(p => p.Categories).FirstAsync(p => p.UserId == UserId);
        if (me.ApprovalStatus != ApprovalStatus.Approved) return Problem(403, "Your profile is waiting for admin approval.");

        var origin = Geo.Point(lat, lng) ?? me.Location;
        var radius = radiusKm ?? me.ServiceRadiusKm;
        var myCategories = me.Categories.Select(c => c.CategoryId).ToList();

        var q = db.Jobs.Where(j => j.Status == JobStatus.Open);
        q = categoryId is { } cid ? q.Where(j => j.CategoryId == cid) : q.Where(j => myCategories.Contains(j.CategoryId));
        if (origin is not null && db.Database.IsRelational())
            q = q.Where(j => j.Address!.Location == null || j.Address.Location.IsWithinDistance(origin, radius * 1000));

        var jobs = await Project(q.OrderByDescending(j => j.CreatedAt).Take(100), origin);
        return jobs.OrderBy(j => j.DistanceKm ?? double.MaxValue).ThenByDescending(j => j.CreatedAt).ToList();
    }

    [Authorize(Roles = "Provider")]
    [HttpGet("assigned")]
    public Task<List<JobDto>> Assigned() =>
        Project(db.Jobs.Where(j => j.AssignedProviderId == UserId).OrderByDescending(j => j.CreatedAt), null);

    [Authorize(Roles = "Provider")]
    [HttpPost("{id:guid}/quotes")]
    public async Task<ActionResult<QuoteDto>> SendQuote(Guid id, CreateQuoteRequest req)
    {
        var me = await db.ProviderProfiles.FindAsync(UserId);
        if (me is null || me.ApprovalStatus != ApprovalStatus.Approved) return Problem(403, "Your profile is waiting for admin approval.");
        var job = await db.Jobs.FirstOrDefaultAsync(j => j.Id == id);
        if (job is null) return NotFound();
        if (job.Status != JobStatus.Open) return Problem(409, "This job is no longer taking quotes.");
        if (await db.Quotes.AnyAsync(q => q.JobId == id && q.ProviderId == UserId))
            return Problem(409, "You have already quoted on this job.");

        if (!me.IsPremium)
        {
            var limit = config.GetValue("Marketplace:FreeQuotesPerMonth", 10);
            var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var used = await db.Quotes.CountAsync(q => q.ProviderId == UserId && q.CreatedAt >= monthStart);
            if (used >= limit)
                return Problem(402, $"You have used your {limit} free quotes this month. Upgrade to Premium for unlimited quotes.");
        }

        var quote = new Quote
        {
            JobId = id, ProviderId = UserId, Price = req.Price, Currency = job.Currency,
            Message = req.Message?.Trim(), AvailableDate = req.AvailableDate,
        };
        db.Quotes.Add(quote);
        var conversation = await db.Conversations.FirstOrDefaultAsync(c => c.JobId == id && c.ProviderId == UserId)
            ?? db.Conversations.Add(new Conversation { JobId = id, ClientId = job.ClientId, ProviderId = UserId }).Entity;
        if (!string.IsNullOrWhiteSpace(req.Message))
            db.Messages.Add(new Message { ConversationId = conversation.Id, SenderId = UserId, Body = req.Message.Trim() });
        await db.SaveChangesAsync();

        await Notify([job.ClientId], "jobUpdated", job.Id);
        return Ok((await ProjectQuotes(db.Quotes.Where(q => q.Id == quote.Id))).Single());
    }

    [Authorize(Roles = "Provider")]
    [HttpGet("quotes/mine")]
    public Task<List<QuoteDto>> MyQuotes() =>
        ProjectQuotes(db.Quotes.Where(q => q.ProviderId == UserId).OrderByDescending(q => q.CreatedAt));

    [Authorize(Roles = "Provider")]
    [HttpPost("quotes/{quoteId:guid}/withdraw")]
    public async Task<IActionResult> Withdraw(Guid quoteId)
    {
        var quote = await db.Quotes.Include(q => q.Job).FirstOrDefaultAsync(q => q.Id == quoteId && q.ProviderId == UserId);
        if (quote is null) return NotFound();
        if (quote.Status != QuoteStatus.Sent) return Problem(409, "Only a pending quote can be withdrawn.");
        quote.Status = QuoteStatus.Withdrawn;
        await db.SaveChangesAsync();
        await Notify([quote.Job!.ClientId], "jobUpdated", quote.JobId);
        return NoContent();
    }

    [Authorize(Roles = "Provider")]
    [HttpPost("{id:guid}/complete")]
    public async Task<IActionResult> Complete(Guid id)
    {
        var job = await db.Jobs.FirstOrDefaultAsync(j => j.Id == id && j.AssignedProviderId == UserId);
        if (job is null) return NotFound();
        if (job.Status is not (JobStatus.Booked or JobStatus.InProgress)) return Problem(409, "Only a booked job can be completed.");
        job.Status = JobStatus.Completed;
        job.CompletedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await Notify([job.ClientId], "jobUpdated", job.Id);
        return NoContent();
    }

    // ---------- Shared ----------

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<JobDto>> Get(Guid id)
    {
        var uid = UserId;
        var isProvider = User.IsInRole("Provider");
        var job = (await Project(db.Jobs.Where(j => j.Id == id), null)).SingleOrDefault();
        if (job is null) return NotFound();

        var canSee = job.ClientId == uid || User.IsInRole("Admin")
            || (isProvider && (job.Status == "Open" || job.AssignedProviderId == uid || job.MyQuote is not null));
        if (!canSee) return NotFound();

        // Only the client and the booked provider see the street address.
        return job.ClientId == uid || job.AssignedProviderId == uid || User.IsInRole("Admin") ? job : job with { AddressLine = null };
    }

    private async Task<List<JobDto>> Project(IQueryable<Job> jobs, NetTopologySuite.Geometries.Point? origin)
    {
        var uid = UserId;
        var rows = await jobs.Select(j => new
        {
            Job = j,
            CategoryName = j.Category!.Name,
            ClientName = db.ClientProfiles.Where(c => c.UserId == j.ClientId).Select(c => c.FullName).FirstOrDefault() ?? "",
            j.Address!.City,
            j.Address.Line1,
            j.Address.Location,
            QuoteCount = j.Quotes.Count(q => q.Status != QuoteStatus.Withdrawn),
            ReviewId = db.Reviews.Where(r => r.JobId == j.Id).Select(r => (Guid?)r.Id).FirstOrDefault(),
            MyQuoteId = j.Quotes.Where(q => q.ProviderId == uid).Select(q => (Guid?)q.Id).FirstOrDefault(),
        }).AsNoTracking().ToListAsync();

        var myQuoteIds = rows.Where(r => r.MyQuoteId != null).Select(r => r.MyQuoteId!.Value).ToList();
        var myQuotes = myQuoteIds.Count == 0 ? [] : (await ProjectQuotes(db.Quotes.Where(q => myQuoteIds.Contains(q.Id)))).ToDictionary(q => q.Id);

        return rows.Select(r => new JobDto(
            r.Job.Id, r.Job.ClientId, r.ClientName, r.Job.CategoryId, r.CategoryName, r.Job.Title, r.Job.Description,
            r.City, r.Line1, r.Location?.Y, r.Location?.X, r.Job.PreferredDate, r.Job.BudgetMin, r.Job.BudgetMax,
            r.Job.Currency, r.Job.Status.ToString(), r.Job.AssignedProviderId, r.QuoteCount, r.ReviewId != null, r.Job.CreatedAt,
            Geo.DistanceKm(origin, r.Location),
            r.MyQuoteId is { } qid && myQuotes.TryGetValue(qid, out var mq) ? mq : null,
            r.Job.PaidAt, r.ReviewId)).ToList();
    }

    private Task<List<QuoteDto>> ProjectQuotes(IQueryable<Quote> quotes) =>
        (from q in quotes
         join p in db.ProviderProfiles on q.ProviderId equals p.UserId
         select new QuoteDto(
             q.Id, q.JobId, q.ProviderId, p.FullName, p.AvgRating, p.ReviewCount, p.IsPremium, q.Price, q.Currency,
             q.Message, q.AvailableDate, q.Status.ToString(),
             db.Conversations.Where(c => c.JobId == q.JobId && c.ProviderId == q.ProviderId).Select(c => (Guid?)c.Id).FirstOrDefault(),
             q.CreatedAt, q.Job!.Title)).AsNoTracking().ToListAsync();

    private Task Notify(IEnumerable<Guid> userIds, string evt, Guid jobId) =>
        hub.Clients.Users(userIds.Distinct().Select(u => u.ToString()).ToList()).SendAsync(evt, new { jobId });

    internal static string CurrencyFor(string countryCode) => countryCode.ToUpperInvariant() switch
    {
        "IN" => "INR",
        "GB" => "GBP",
        "AE" => "AED",
        "CA" => "CAD",
        "AU" => "AUD",
        _ => "USD",
    };
}
