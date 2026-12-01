using HouseHold.Domain.Entities;
using HouseHold.Domain.Enums;
using HouseHold.Infrastructure.Persistence;
using HouseHold.Server.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace HouseHold.Server.Controllers;

[Route("api/providers")]
public class ProvidersController(AppDbContext db) : ApiControllerBase
{
    public record CategoryRef(Guid Id, string Name);

    public record ProviderDto(
        Guid Id, string FullName, string? Bio, string? PhotoUrl, int YearsOfExperience, int ServiceRadiusKm,
        double? Latitude, double? Longitude, string ApprovalStatus, decimal AvgRating, int ReviewCount, bool IsPremium,
        IReadOnlyList<CategoryRef> Categories, double? DistanceKm, DateTime? PremiumUntil);

    public record UpdateProfileRequest(
        [MaxLength(1000)] string? Bio,
        [Range(0, 60)] int YearsOfExperience,
        [Range(1, 200)] int ServiceRadiusKm,
        [Range(-90, 90)] double? Latitude,
        [Range(-180, 180)] double? Longitude,
        [Required, MinLength(1)] List<Guid> CategoryIds);

    public record ReviewDto(Guid Id, int Rating, string? Comment, string ClientName, DateTime CreatedAt);

    [Authorize(Roles = "Provider")]
    [HttpGet("me")]
    public async Task<ActionResult<ProviderDto>> Me()
    {
        var p = await Load(UserId);
        return p is null ? NotFound() : Ok(ToDto(p, null));
    }

    [Authorize(Roles = "Provider")]
    [HttpPut("me")]
    public async Task<ActionResult<ProviderDto>> UpdateMe(UpdateProfileRequest req)
    {
        var p = await Load(UserId);
        if (p is null) return NotFound();

        var ids = req.CategoryIds.Distinct().ToList();
        var valid = await db.Categories.Where(c => ids.Contains(c.Id) && c.IsActive).Select(c => c.Id).ToListAsync();
        if (valid.Count != ids.Count) return Problem(400, "One or more categories are not valid.");

        p.Bio = req.Bio?.Trim();
        p.YearsOfExperience = req.YearsOfExperience;
        p.ServiceRadiusKm = req.ServiceRadiusKm;
        p.Location = Geo.Point(req.Latitude, req.Longitude);
        db.ProviderCategories.RemoveRange(p.Categories.Where(c => !ids.Contains(c.CategoryId)));
        foreach (var id in ids.Where(id => p.Categories.All(c => c.CategoryId != id)))
            p.Categories.Add(new ProviderCategory { ProviderId = p.UserId, CategoryId = id });
        await db.SaveChangesAsync();

        return Ok(ToDto((await Load(UserId))!, null));
    }

    /// <summary>Approved providers, optionally filtered by category and by distance from a point.</summary>
    [HttpGet]
    public async Task<IEnumerable<ProviderDto>> Search(Guid? categoryId, double? lat, double? lng, int radiusKm = 25)
    {
        var q = db.ProviderProfiles.AsNoTracking()
            .Include(p => p.Categories).ThenInclude(c => c.Category)
            .Where(p => p.ApprovalStatus == ApprovalStatus.Approved);
        if (categoryId is { } cid) q = q.Where(p => p.Categories.Any(c => c.CategoryId == cid));

        var origin = Geo.Point(lat, lng);
        if (origin is not null && db.Database.IsRelational())
            q = q.Where(p => p.Location != null && p.Location.IsWithinDistance(origin, radiusKm * 1000));

        var list = await q.OrderByDescending(p => p.IsPremium).ThenByDescending(p => p.AvgRating).Take(100).ToListAsync();
        return list.Select(p => ToDto(p, Geo.DistanceKm(origin, p.Location)))
            .OrderByDescending(p => p.IsPremium).ThenBy(p => p.DistanceKm ?? double.MaxValue).ThenByDescending(p => p.AvgRating);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProviderDto>> Get(Guid id)
    {
        var p = await Load(id);
        return p is null || p.ApprovalStatus != ApprovalStatus.Approved ? NotFound() : Ok(ToDto(p, null));
    }

    [HttpGet("{id:guid}/reviews")]
    public async Task<IEnumerable<ReviewDto>> Reviews(Guid id) =>
        await (from r in db.Reviews.AsNoTracking()
               join c in db.ClientProfiles on r.ClientId equals c.UserId
               where r.ProviderId == id && !r.IsHidden
               orderby r.CreatedAt descending
               select new ReviewDto(r.Id, r.Rating, r.Comment, c.FullName, r.CreatedAt)).Take(50).ToListAsync();

    private Task<ProviderProfile?> Load(Guid id) =>
        db.ProviderProfiles.Include(p => p.Categories).ThenInclude(c => c.Category).FirstOrDefaultAsync(p => p.UserId == id);

    internal static ProviderDto ToDto(ProviderProfile p, double? distanceKm) => new(
        p.UserId, p.FullName, p.Bio, p.PhotoUrl, p.YearsOfExperience, p.ServiceRadiusKm,
        p.Location?.Y, p.Location?.X, p.ApprovalStatus.ToString(), p.AvgRating, p.ReviewCount, p.IsPremium,
        p.Categories.Where(c => c.Category != null).Select(c => new CategoryRef(c.CategoryId, c.Category!.Name)).OrderBy(c => c.Name).ToList(),
        distanceKm, p.PremiumUntil);
}
