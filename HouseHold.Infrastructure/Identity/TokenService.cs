using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using HouseHold.Application.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace HouseHold.Infrastructure.Identity;

public class JwtOptions
{
    public const string Section = "Jwt";
    public string Issuer { get; set; } = "HouseHold";
    public string Audience { get; set; } = "HouseHold";
    public string Key { get; set; } = "";
    public int AccessTokenMinutes { get; set; } = 60;
}

public class TokenService(IOptions<JwtOptions> options) : ITokenService
{
    private readonly JwtOptions _opt = options.Value;

    public (string Token, DateTime ExpiresAt) CreateToken(Guid userId, string email, string role, string countryCode)
    {
        var expires = DateTime.UtcNow.AddMinutes(_opt.AccessTokenMinutes);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, email),
            new Claim(ClaimTypes.Role, role),
            new Claim("country", countryCode),
        };
        var creds = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opt.Key)), SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(_opt.Issuer, _opt.Audience, claims, expires: expires, signingCredentials: creds);
        return (new JwtSecurityTokenHandler().WriteToken(token), expires);
    }
}
