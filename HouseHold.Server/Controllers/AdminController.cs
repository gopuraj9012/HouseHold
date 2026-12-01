using HouseHold.Domain.Enums;
using HouseHold.Infrastructure.Persistence;
using HouseHold.Server.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HouseHold.Server.Controllers;

/// <summary>Minimal provider approval so step 3 can be used end to end. The full admin panel is step 4.</summary>
[Authorize(Roles = "Admin")]
[Route("api/admin")]
public class AdminController(AppDbContext db) : ApiControllerBase
{
    [HttpGet("providers/pending")]
    public async Task<IEnumerable<ProvidersController.ProviderDto>> Pending() =>
        (await db.ProviderProfiles.AsNoTracking().Include(p => p.Categories).ThenInclude(c => c.Category)
            .Where(p => p.ApprovalStatus == ApprovalStatus.Pending).OrderBy(p => p.FullName).ToListAsync())
        .Select(p => ProvidersController.ToDto(p, null));

    [HttpPost("providers/{id:guid}/approve")]
    public Task<IActionResult> Approve(Guid id) => SetStatus(id, ApprovalStatus.Approved);

    [HttpPost("providers/{id:guid}/reject")]
    public Task<IActionResult> Reject(Guid id) => SetStatus(id, ApprovalStatus.Rejected);

    private async Task<IActionResult> SetStatus(Guid id, ApprovalStatus status)
    {
        var p = await db.ProviderProfiles.FindAsync(id);
        if (p is null) return NotFound();
        p.ApprovalStatus = status;
        await db.SaveChangesAsync();
        return NoContent();
    }
}
