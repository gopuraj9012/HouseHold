using System.ComponentModel.DataAnnotations;
using HouseHold.Domain.Entities;
using HouseHold.Domain.Enums;
using HouseHold.Infrastructure.Persistence;
using HouseHold.Server.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HouseHold.Server.Controllers;

/// <summary>Any signed-in user can flag a user, job, review or message for an admin to look at.</summary>
[Authorize]
[Route("api/reports")]
public class ReportsController(AppDbContext db) : ApiControllerBase
{
    public record CreateReportRequest(
        [Required] string TargetType,
        [Required] Guid TargetId,
        [Required, MinLength(5), MaxLength(1000)] string Reason);

    [HttpPost]
    public async Task<IActionResult> Create(CreateReportRequest req)
    {
        if (!Enum.TryParse<ReportTargetType>(req.TargetType, true, out var type) || !Enum.IsDefined(type))
            return Problem(400, "Choose what you are reporting.");
        var uid = UserId;
        if (type == ReportTargetType.User && req.TargetId == uid) return Problem(400, "You can't report yourself.");

        var exists = type switch
        {
            ReportTargetType.User => await db.Users.AnyAsync(u => u.Id == req.TargetId),
            ReportTargetType.Job => await db.Jobs.AnyAsync(j => j.Id == req.TargetId),
            ReportTargetType.Review => await db.Reviews.AnyAsync(r => r.Id == req.TargetId),
            // Only people in the conversation can report a message in it.
            ReportTargetType.Message => await db.Messages.AnyAsync(m => m.Id == req.TargetId &&
                db.Conversations.Any(c => c.Id == m.ConversationId && (c.ClientId == uid || c.ProviderId == uid))),
            _ => false,
        };
        if (!exists) return NotFound();

        if (await db.Reports.AnyAsync(r => r.ReporterId == uid && r.TargetType == type && r.TargetId == req.TargetId && r.Status == ReportStatus.Open))
            return Problem(409, "You have already reported this. An admin will look at it soon.");

        db.Reports.Add(new Report { ReporterId = uid, TargetType = type, TargetId = req.TargetId, Reason = req.Reason.Trim() });
        await db.SaveChangesAsync();
        return NoContent();
    }
}
