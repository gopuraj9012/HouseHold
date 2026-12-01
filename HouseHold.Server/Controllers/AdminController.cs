using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using HouseHold.Domain.Entities;
using HouseHold.Domain.Enums;
using HouseHold.Infrastructure.Identity;
using HouseHold.Infrastructure.Persistence;
using HouseHold.Server.Hubs;
using HouseHold.Server.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HouseHold.Server.Controllers;

/// <summary>Moderation and back-office tools. Admin accounts only.</summary>
[Authorize(Roles = "Admin")]
[Route("api/admin")]
public partial class AdminController(AppDbContext db, IHubContext<ChatHub> hub) : ApiControllerBase
{
    public record MoneyTotal(string Currency, decimal Gross, decimal Commission);

    public record StatsDto(
        int Clients, int Providers, int PendingProviders, int SuspendedUsers, int OpenJobs, int BookedJobs,
        int CompletedJobs, int OpenReports, int PremiumProviders, IReadOnlyList<MoneyTotal> Revenue);

    public record UserDto(
        Guid Id, string Email, string FullName, string Role, string Status, string CountryCode, DateTime CreatedAt,
        string? ApprovalStatus, bool IsPremium);

    public record AdminJobDto(
        Guid Id, string Title, string CategoryName, string City, string ClientName, string? ProviderName, string Status,
        decimal? BudgetMax, string Currency, int QuoteCount, bool IsPaid, DateTime CreatedAt);

    public record AdminReviewDto(
        Guid Id, Guid JobId, string JobTitle, Guid ProviderId, string ProviderName, string ClientName, int Rating,
        string? Comment, bool IsHidden, DateTime CreatedAt);

    public record ReportDto(
        Guid Id, string TargetType, Guid TargetId, string TargetSummary, string Reason, string ReporterName,
        string Status, string? AdminNote, DateTime CreatedAt, DateTime? ResolvedAt);

    public record AdminCategoryDto(Guid Id, string Name, string Slug, bool IsActive, int ProviderCount, int JobCount);

    public record CategoryRequest([Required, MaxLength(80)] string Name, bool IsActive = true);

    public record ResolveRequest([MaxLength(1000)] string? Note);

    public record AdminPaymentDto(
        Guid Id, string Purpose, string PayerName, string? JobTitle, string Gateway, decimal Amount, string Currency,
        decimal Commission, string Status, DateTime CreatedAt, DateTime? PaidAt);

    // ---------- Dashboard ----------

    [HttpGet("stats")]
    public async Task<StatsDto> Stats()
    {
        var revenue = await db.Payments.Where(p => p.Status == PaymentStatus.Succeeded)
            .GroupBy(p => p.Currency)
            .Select(g => new MoneyTotal(g.Key, g.Sum(p => p.Amount), g.Sum(p => p.Commission)))
            .ToListAsync();
        return new StatsDto(
            await db.Users.CountAsync(u => u.Role == UserRole.Client),
            await db.Users.CountAsync(u => u.Role == UserRole.Provider),
            await db.ProviderProfiles.CountAsync(p => p.ApprovalStatus == ApprovalStatus.Pending),
            await db.Users.CountAsync(u => u.Status == UserStatus.Suspended),
            await db.Jobs.CountAsync(j => j.Status == JobStatus.Open),
            await db.Jobs.CountAsync(j => j.Status == JobStatus.Booked || j.Status == JobStatus.InProgress),
            await db.Jobs.CountAsync(j => j.Status == JobStatus.Completed),
            await db.Reports.CountAsync(r => r.Status == ReportStatus.Open),
            await db.ProviderProfiles.CountAsync(p => p.IsPremium),
            revenue.OrderBy(r => r.Currency).ToList());
    }

    // ---------- Users ----------

    [HttpGet("users")]
    public async Task<List<UserDto>> Users(string? q, string? role, string? status)
    {
        var users = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            users = users.Where(u => u.Email!.Contains(term) || u.FullName.Contains(term));
        }
        if (Enum.TryParse<UserRole>(role, true, out var r)) users = users.Where(u => u.Role == r);
        if (Enum.TryParse<UserStatus>(status, true, out var s)) users = users.Where(u => u.Status == s);

        return await (from u in users
                      join p in db.ProviderProfiles on u.Id equals p.UserId into pp
                      from p in pp.DefaultIfEmpty()
                      orderby u.CreatedAt descending
                      select new UserDto(
                          u.Id, u.Email!, u.FullName, u.Role.ToString(), u.Status.ToString(), u.CountryCode, u.CreatedAt,
                          p == null ? null : p.ApprovalStatus.ToString(), p != null && p.IsPremium))
            .Take(200).ToListAsync();
    }

    [HttpPost("users/{id:guid}/suspend")]
    public Task<IActionResult> Suspend(Guid id) => SetUserStatus(id, UserStatus.Suspended);

    [HttpPost("users/{id:guid}/unsuspend")]
    public Task<IActionResult> Unsuspend(Guid id) => SetUserStatus(id, UserStatus.Active);

    private async Task<IActionResult> SetUserStatus(Guid id, UserStatus status)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == id);
        if (user is null) return NotFound();
        if (user.Role == UserRole.Admin) return Problem(409, "Admin accounts can't be suspended here.");
        user.Status = status;
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ---------- Providers ----------

    [HttpGet("providers")]
    public async Task<IEnumerable<ProvidersController.ProviderDto>> Providers(string? status = "Pending")
    {
        var q = db.ProviderProfiles.AsNoTracking().Include(p => p.Categories).ThenInclude(c => c.Category).AsQueryable();
        if (Enum.TryParse<ApprovalStatus>(status, true, out var s)) q = q.Where(p => p.ApprovalStatus == s);
        return (await q.OrderBy(p => p.FullName).Take(200).ToListAsync()).Select(p => ProvidersController.ToDto(p, null));
    }

    [HttpGet("providers/pending")]
    public Task<IEnumerable<ProvidersController.ProviderDto>> Pending() => Providers("Pending");

    [HttpPost("providers/{id:guid}/approve")]
    public Task<IActionResult> Approve(Guid id) => SetApproval(id, ApprovalStatus.Approved);

    [HttpPost("providers/{id:guid}/reject")]
    public Task<IActionResult> Reject(Guid id) => SetApproval(id, ApprovalStatus.Rejected);

    private async Task<IActionResult> SetApproval(Guid id, ApprovalStatus status)
    {
        var p = await db.ProviderProfiles.FindAsync(id);
        if (p is null) return NotFound();
        p.ApprovalStatus = status;
        await db.SaveChangesAsync();
        return NoContent();
    }

    // ---------- Jobs ----------

    [HttpGet("jobs")]
    public async Task<List<AdminJobDto>> Jobs(string? status, string? q)
    {
        var jobs = db.Jobs.AsNoTracking();
        if (Enum.TryParse<JobStatus>(status, true, out var s)) jobs = jobs.Where(j => j.Status == s);
        if (!string.IsNullOrWhiteSpace(q)) jobs = jobs.Where(j => j.Title.Contains(q.Trim()));
        return await jobs.OrderByDescending(j => j.CreatedAt).Take(200).Select(j => new AdminJobDto(
            j.Id, j.Title, j.Category!.Name, j.Address!.City,
            db.ClientProfiles.Where(c => c.UserId == j.ClientId).Select(c => c.FullName).FirstOrDefault() ?? "",
            db.ProviderProfiles.Where(p => p.UserId == j.AssignedProviderId).Select(p => p.FullName).FirstOrDefault(),
            j.Status.ToString(), j.BudgetMax, j.Currency, j.Quotes.Count(x => x.Status != QuoteStatus.Withdrawn),
            j.PaidAt != null, j.CreatedAt)).ToListAsync();
    }

    /// <summary>Takes down a job that breaks the rules. Paid jobs are left alone so money is not stranded.</summary>
    [HttpPost("jobs/{id:guid}/cancel")]
    public async Task<IActionResult> CancelJob(Guid id)
    {
        var job = await db.Jobs.Include(j => j.Quotes).FirstOrDefaultAsync(j => j.Id == id);
        if (job is null) return NotFound();
        if (job.PaidAt is not null) return Problem(409, "This job is paid. Refund it in the payment dashboard first.");
        if (job.Status is JobStatus.Completed or JobStatus.Cancelled) return Problem(409, "This job is already closed.");
        job.Status = JobStatus.Cancelled;
        foreach (var quote in job.Quotes.Where(x => x.Status == QuoteStatus.Sent)) quote.Status = QuoteStatus.Declined;
        await db.SaveChangesAsync();
        var notify = job.Quotes.Select(x => x.ProviderId).Append(job.ClientId).Distinct().Select(u => u.ToString()).ToList();
        await hub.Clients.Users(notify).SendAsync("jobUpdated", new { jobId = job.Id });
        return NoContent();
    }

    // ---------- Reviews ----------

    [HttpGet("reviews")]
    public Task<List<AdminReviewDto>> Reviews(bool? hidden) =>
        (from r in db.Reviews.AsNoTracking()
         where hidden == null || r.IsHidden == hidden
         join j in db.Jobs on r.JobId equals j.Id
         join p in db.ProviderProfiles on r.ProviderId equals p.UserId
         join c in db.ClientProfiles on r.ClientId equals c.UserId
         orderby r.CreatedAt descending
         select new AdminReviewDto(r.Id, r.JobId, j.Title, r.ProviderId, p.FullName, c.FullName, r.Rating, r.Comment,
             r.IsHidden, r.CreatedAt)).Take(200).ToListAsync();

    [HttpPost("reviews/{id:guid}/hide")]
    public Task<IActionResult> HideReview(Guid id) => SetReviewHidden(id, true);

    [HttpPost("reviews/{id:guid}/unhide")]
    public Task<IActionResult> UnhideReview(Guid id) => SetReviewHidden(id, false);

    private async Task<IActionResult> SetReviewHidden(Guid id, bool hidden)
    {
        var review = await db.Reviews.FindAsync(id);
        if (review is null) return NotFound();
        review.IsHidden = hidden;
        await db.SaveChangesAsync();
        await RecalculateRating(review.ProviderId);
        return NoContent();
    }

    /// <summary>A provider's rating only counts reviews that are visible.</summary>
    private async Task RecalculateRating(Guid providerId)
    {
        var provider = await db.ProviderProfiles.FindAsync(providerId);
        if (provider is null) return;
        var ratings = await db.Reviews.Where(r => r.ProviderId == providerId && !r.IsHidden).Select(r => r.Rating).ToListAsync();
        provider.ReviewCount = ratings.Count;
        provider.AvgRating = ratings.Count == 0 ? 0 : Math.Round((decimal)ratings.Average(), 2);
        await db.SaveChangesAsync();
    }

    // ---------- Reports ----------

    [HttpGet("reports")]
    public async Task<List<ReportDto>> Reports(string? status = "Open")
    {
        var q = db.Reports.AsNoTracking();
        if (Enum.TryParse<ReportStatus>(status, true, out var s)) q = q.Where(r => r.Status == s);
        var rows = await (from r in q
                          join u in db.Users on r.ReporterId equals u.Id
                          orderby r.CreatedAt descending
                          select new { Report = r, ReporterName = u.FullName }).Take(200).ToListAsync();

        var summaries = await Summaries(rows.Select(r => r.Report).ToList());
        return rows.Select(x => new ReportDto(
            x.Report.Id, x.Report.TargetType.ToString(), x.Report.TargetId,
            summaries.GetValueOrDefault((x.Report.TargetType, x.Report.TargetId), "(deleted)"),
            x.Report.Reason, x.ReporterName, x.Report.Status.ToString(), x.Report.AdminNote, x.Report.CreatedAt,
            x.Report.ResolvedAt)).ToList();
    }

    [HttpPost("reports/{id:guid}/resolve")]
    public Task<IActionResult> ResolveReport(Guid id, ResolveRequest? req) => CloseReport(id, ReportStatus.Resolved, req?.Note);

    [HttpPost("reports/{id:guid}/dismiss")]
    public Task<IActionResult> DismissReport(Guid id, ResolveRequest? req) => CloseReport(id, ReportStatus.Dismissed, req?.Note);

    private async Task<IActionResult> CloseReport(Guid id, ReportStatus status, string? note)
    {
        var report = await db.Reports.FindAsync(id);
        if (report is null) return NotFound();
        report.Status = status;
        report.AdminNote = note?.Trim();
        report.ResolvedBy = UserId;
        report.ResolvedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>A one-line description of each reported item, so admins can triage without clicking through.</summary>
    private async Task<Dictionary<(ReportTargetType, Guid), string>> Summaries(List<Report> reports)
    {
        var result = new Dictionary<(ReportTargetType, Guid), string>();
        List<Guid> Ids(ReportTargetType t) => reports.Where(r => r.TargetType == t).Select(r => r.TargetId).Distinct().ToList();

        var userIds = Ids(ReportTargetType.User);
        foreach (var u in await db.Users.Where(u => userIds.Contains(u.Id)).Select(u => new { u.Id, u.FullName, u.Role }).ToListAsync())
            result[(ReportTargetType.User, u.Id)] = $"{u.Role}: {u.FullName}";

        var jobIds = Ids(ReportTargetType.Job);
        foreach (var j in await db.Jobs.Where(j => jobIds.Contains(j.Id)).Select(j => new { j.Id, j.Title }).ToListAsync())
            result[(ReportTargetType.Job, j.Id)] = $"Job: {j.Title}";

        var reviewIds = Ids(ReportTargetType.Review);
        foreach (var r in await db.Reviews.Where(r => reviewIds.Contains(r.Id)).Select(r => new { r.Id, r.Rating, r.Comment }).ToListAsync())
            result[(ReportTargetType.Review, r.Id)] = $"{r.Rating}★ review: {Clip(r.Comment ?? "(no comment)")}";

        var messageIds = Ids(ReportTargetType.Message);
        foreach (var m in await db.Messages.Where(m => messageIds.Contains(m.Id)).Select(m => new { m.Id, m.Body }).ToListAsync())
            result[(ReportTargetType.Message, m.Id)] = $"Message: {Clip(m.Body)}";

        return result;
    }

    private static string Clip(string s) => s.Length <= 120 ? s : s[..117] + "...";

    // ---------- Categories ----------

    [HttpGet("categories")]
    public Task<List<AdminCategoryDto>> Categories() =>
        db.Categories.AsNoTracking().OrderBy(c => c.Name).Select(c => new AdminCategoryDto(
            c.Id, c.Name, c.Slug, c.IsActive,
            db.ProviderCategories.Count(pc => pc.CategoryId == c.Id),
            db.Jobs.Count(j => j.CategoryId == c.Id))).ToListAsync();

    [HttpPost("categories")]
    public async Task<ActionResult<AdminCategoryDto>> CreateCategory(CategoryRequest req)
    {
        var name = req.Name.Trim();
        var slug = Slugify(name);
        if (slug.Length == 0) return Problem(400, "Enter a category name.");
        if (await db.Categories.AnyAsync(c => c.Slug == slug)) return Problem(409, "A category with this name already exists.");
        var category = new Category { Name = name, Slug = slug, IsActive = req.IsActive };
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        return new AdminCategoryDto(category.Id, category.Name, category.Slug, category.IsActive, 0, 0);
    }

    /// <summary>Renames or hides a category. Categories are never deleted because jobs refer to them.</summary>
    [HttpPut("categories/{id:guid}")]
    public async Task<IActionResult> UpdateCategory(Guid id, CategoryRequest req)
    {
        var category = await db.Categories.FindAsync(id);
        if (category is null) return NotFound();
        var name = req.Name.Trim();
        var slug = Slugify(name);
        if (slug.Length == 0) return Problem(400, "Enter a category name.");
        if (await db.Categories.AnyAsync(c => c.Slug == slug && c.Id != id)) return Problem(409, "A category with this name already exists.");
        category.Name = name;
        category.Slug = slug;
        category.IsActive = req.IsActive;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonSlug();

    internal static string Slugify(string name) => NonSlug().Replace(name.ToLowerInvariant(), "-").Trim('-');

    // ---------- Payments ----------

    [HttpGet("payments")]
    public Task<List<AdminPaymentDto>> Payments(string? status)
    {
        var payments = db.Payments.AsNoTracking();
        if (Enum.TryParse<PaymentStatus>(status, true, out var s)) payments = payments.Where(p => p.Status == s);
        return (from p in payments
         join u in db.Users on p.PayerId equals u.Id
         orderby p.CreatedAt descending
         select new AdminPaymentDto(
             p.Id, p.Purpose.ToString(), u.FullName, db.Jobs.Where(j => j.Id == p.JobId).Select(j => j.Title).FirstOrDefault(),
             p.Gateway.ToString(), p.Amount, p.Currency, p.Commission, p.Status.ToString(), p.CreatedAt, p.PaidAt))
        .Take(200).ToListAsync();
    }
}
