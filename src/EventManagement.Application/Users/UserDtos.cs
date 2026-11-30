using System.ComponentModel.DataAnnotations;

namespace EventManagement.Application.Users;

public class UserDto
{
    public string Id { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
    public bool IsActive { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>True after too many wrong passwords. An admin can unlock the account.</summary>
    public bool IsLockedOut { get; set; }
    public DateTime? LockoutEndUtc { get; set; }
}

public class UserQuery
{
    /// <summary>Matches part of the name or email.</summary>
    public string? Search { get; set; }

    /// <summary>SuperAdmin, Organiser or Participant.</summary>
    public string? Role { get; set; }

    public bool? IsActive { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class CreateUserRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = string.Empty;
}

public class UpdateUserRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;
}

public class AssignRoleRequest
{
    [Required]
    public string Role { get; set; } = string.Empty;
}

public class RoleDto
{
    public string Name { get; set; } = string.Empty;
    public int UserCount { get; set; }
}
