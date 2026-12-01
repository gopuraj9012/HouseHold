using HouseHold.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace HouseHold.Infrastructure.Identity;

public class AppUser : IdentityUser<Guid>
{
    public string FullName { get; set; } = "";
    public string CountryCode { get; set; } = "IN";
    public UserRole Role { get; set; }
    public UserStatus Status { get; set; } = UserStatus.Active;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
