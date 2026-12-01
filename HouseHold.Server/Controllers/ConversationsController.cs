using System.ComponentModel.DataAnnotations;
using HouseHold.Domain.Entities;
using HouseHold.Infrastructure.Persistence;
using HouseHold.Server.Hubs;
using HouseHold.Server.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HouseHold.Server.Controllers;

[Authorize]
[Route("api/conversations")]
public class ConversationsController(AppDbContext db, IHubContext<ChatHub> hub) : ApiControllerBase
{
    public record ConversationDto(
        Guid Id, Guid JobId, string JobTitle, Guid OtherUserId, string OtherName, string? LastMessage,
        DateTime? LastMessageAt, int Unread);

    public record MessageDto(Guid Id, Guid ConversationId, Guid SenderId, string Body, DateTime CreatedAt, DateTime? ReadAt);

    public record SendRequest([Required, MaxLength(4000)] string Body);

    [HttpGet]
    public async Task<IEnumerable<ConversationDto>> List()
    {
        var uid = UserId;
        var rows = await db.Conversations.AsNoTracking()
            .Where(c => c.ClientId == uid || c.ProviderId == uid)
            .Select(c => new
            {
                c.Id, c.JobId, JobTitle = c.Job!.Title,
                OtherId = c.ClientId == uid ? c.ProviderId : c.ClientId,
                ClientName = db.ClientProfiles.Where(p => p.UserId == c.ClientId).Select(p => p.FullName).FirstOrDefault(),
                ProviderName = db.ProviderProfiles.Where(p => p.UserId == c.ProviderId).Select(p => p.FullName).FirstOrDefault(),
                IsClient = c.ClientId == uid,
                Last = c.Messages.OrderByDescending(m => m.CreatedAt).Select(m => new { m.Body, m.CreatedAt }).FirstOrDefault(),
                Unread = c.Messages.Count(m => m.SenderId != uid && m.ReadAt == null),
                c.CreatedAt,
            }).ToListAsync();

        return rows
            .Select(r => new ConversationDto(r.Id, r.JobId, r.JobTitle, r.OtherId,
                (r.IsClient ? r.ProviderName : r.ClientName) ?? "", r.Last?.Body, r.Last?.CreatedAt, r.Unread))
            .OrderByDescending(c => c.LastMessageAt ?? DateTime.MinValue);
    }

    [HttpGet("{id:guid}/messages")]
    public async Task<ActionResult<IEnumerable<MessageDto>>> Messages(Guid id, DateTime? before, int take = 100)
    {
        if (await Find(id) is null) return NotFound();
        var q = db.Messages.AsNoTracking().Where(m => m.ConversationId == id);
        if (before is { } b) q = q.Where(m => m.CreatedAt < b);
        var page = await q.OrderByDescending(m => m.CreatedAt).Take(Math.Clamp(take, 1, 200))
            .Select(m => new MessageDto(m.Id, m.ConversationId, m.SenderId, m.Body, m.CreatedAt, m.ReadAt)).ToListAsync();
        page.Reverse();
        return page;
    }

    [HttpPost("{id:guid}/messages")]
    public async Task<ActionResult<MessageDto>> Send(Guid id, SendRequest req)
    {
        var c = await Find(id);
        if (c is null) return NotFound();
        var body = req.Body.Trim();
        if (body.Length == 0) return Problem(400, "Message is empty.");

        var msg = new Message { ConversationId = id, SenderId = UserId, Body = body };
        db.Messages.Add(msg);
        await db.SaveChangesAsync();

        var dto = new MessageDto(msg.Id, id, msg.SenderId, msg.Body, msg.CreatedAt, null);
        await hub.Clients.Users([c.ClientId.ToString(), c.ProviderId.ToString()]).SendAsync("message", dto);
        return Ok(dto);
    }

    [HttpPost("{id:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid id)
    {
        if (await Find(id) is null) return NotFound();
        var uid = UserId;
        var unread = await db.Messages.Where(m => m.ConversationId == id && m.SenderId != uid && m.ReadAt == null).ToListAsync();
        foreach (var m in unread) m.ReadAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private Task<Conversation?> Find(Guid id)
    {
        var uid = UserId;
        return db.Conversations.FirstOrDefaultAsync(c => c.Id == id && (c.ClientId == uid || c.ProviderId == uid));
    }
}
