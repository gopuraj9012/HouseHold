using HouseHold.Application.Auth;
using HouseHold.Domain.Entities;
using HouseHold.Domain.Enums;
using HouseHold.Infrastructure.Identity;
using HouseHold.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HouseHold.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(UserManager<AppUser> users, AppDbContext db, ITokenService tokens) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest req)
    {
        // Only clients and providers can self-register; admins are created by an admin.
        if (!Enum.TryParse<UserRole>(req.Role, true, out var role) || role == UserRole.Admin)
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["Role"] = ["Role must be Client or Provider."],
            }));

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            UserName = req.Email,
            Email = req.Email,
            PhoneNumber = req.Phone,
            FullName = req.FullName.Trim(),
            CountryCode = req.CountryCode.ToUpperInvariant(),
            Role = role,
        };

        await using var tx = db.Database.IsRelational() ? await db.Database.BeginTransactionAsync() : null;
        var result = await users.CreateAsync(user, req.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError(e.Code, e.Description);
            return ValidationProblem(ModelState);
        }

        if (role == UserRole.Provider)
            db.ProviderProfiles.Add(new ProviderProfile { UserId = user.Id, FullName = user.FullName });
        else
            db.ClientProfiles.Add(new ClientProfile { UserId = user.Id, FullName = user.FullName });
        await db.SaveChangesAsync();
        if (tx is not null) await tx.CommitAsync();

        return Ok(Issue(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest req)
    {
        var user = await users.FindByEmailAsync(req.Email);
        if (user is null || user.Status != UserStatus.Active || !await users.CheckPasswordAsync(user, req.Password))
            return Unauthorized(new ProblemDetails { Title = "Invalid email or password." });
        return Ok(Issue(user));
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserSummary>> Me()
    {
        var id = User.FindFirst("sub")?.Value;
        var user = id is null ? null : await users.FindByIdAsync(id);
        return user is null ? Unauthorized() : Ok(Summary(user));
    }

    private AuthResponse Issue(AppUser u)
    {
        var (token, expires) = tokens.CreateToken(u.Id, u.Email!, u.Role.ToString(), u.CountryCode);
        return new AuthResponse(token, expires, Summary(u));
    }

    private static UserSummary Summary(AppUser u) =>
        new(u.Id, u.Email!, u.FullName, u.Role.ToString(), u.CountryCode);
}
