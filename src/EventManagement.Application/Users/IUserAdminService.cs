using EventManagement.Application.Common;

namespace EventManagement.Application.Users;

/// <summary>User management for Super Admins. adminUserId is the admin performing the action, used to stop admins locking themselves out.</summary>
public interface IUserAdminService
{
    Task<PagedResult<UserDto>> ListAsync(UserQuery query);
    Task<UserDto> GetAsync(string id);
    Task<UserDto> CreateAsync(CreateUserRequest request);
    Task<UserDto> UpdateAsync(string id, UpdateUserRequest request);

    /// <summary>Gives the user exactly one role, replacing any previous role.</summary>
    Task<UserDto> AssignRoleAsync(string id, string role, string adminUserId);

    Task<UserDto> SetActiveAsync(string id, bool isActive, string adminUserId);

    /// <summary>Sets a new random password and returns it once. Also unlocks the account.</summary>
    Task<string> ResetPasswordAsync(string id, string adminUserId);

    Task<UserDto> UnlockAsync(string id);
    Task<IReadOnlyList<RoleDto>> GetRolesAsync();
}
