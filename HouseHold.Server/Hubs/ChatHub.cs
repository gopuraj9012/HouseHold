using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace HouseHold.Server.Hubs;

/// <summary>
/// Pushes new chat messages and job updates to signed-in users. Clients only listen;
/// they send messages through the REST API so every message is validated and stored first.
/// </summary>
[Authorize]
public class ChatHub : Hub
{
    public const string Path = "/hubs/chat";
}

/// <summary>Uses the JWT "sub" claim as the SignalR user id so we can target users directly.</summary>
public class SubUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User?.FindFirst("sub")?.Value;
}
