using System.ComponentModel.DataAnnotations;

namespace HouseHold.Application.Auth;

public record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(8)] string Password,
    [Required, MaxLength(120)] string FullName,
    [Phone] string? Phone,
    [Required, StringLength(2, MinimumLength = 2)] string CountryCode,
    [Required] string Role);

public record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);

public record AuthResponse(string AccessToken, DateTime ExpiresAt, UserSummary User);

public record UserSummary(Guid Id, string Email, string FullName, string Role, string CountryCode);

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateToken(Guid userId, string email, string role, string countryCode);
}
