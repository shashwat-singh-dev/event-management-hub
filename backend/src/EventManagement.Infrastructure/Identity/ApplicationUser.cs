using Microsoft.AspNetCore.Identity;

namespace EventManagement.Infrastructure.Identity;

/// <summary>
/// The login account. Extends ASP.NET Identity's built-in user with a few app-specific fields.
/// Users are deactivated (IsActive = false), never deleted, so booking history stays intact.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
