using Microsoft.AspNetCore.Mvc;

namespace HouseHold.Server.Infrastructure;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    /// <summary>The signed-in user's id from the JWT "sub" claim.</summary>
    protected Guid UserId => Guid.Parse(User.FindFirst("sub")?.Value
        ?? throw new InvalidOperationException("No authenticated user."));

    protected ObjectResult Problem(int status, string title) =>
        StatusCode(status, new ProblemDetails { Status = status, Title = title });
}
