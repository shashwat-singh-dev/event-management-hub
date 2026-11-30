using System.Security.Cryptography;
using EventManagement.Application.Common;
using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Users;
using EventManagement.Domain.Constants;
using EventManagement.Infrastructure.Identity;
using EventManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.Infrastructure.Services;

public class UserAdminService : IUserAdminService
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly TimeProvider _clock;

    public UserAdminService(AppDbContext db, UserManager<ApplicationUser> users, TimeProvider clock)
    {
        _db = db;
        _users = users;
        _clock = clock;
    }

    // ------------------------------------------------------------------ read

    public async Task<PagedResult<UserDto>> ListAsync(UserQuery query)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        IQueryable<ApplicationUser> q = _db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim();
            q = q.Where(u => u.FullName.Contains(term) || (u.Email != null && u.Email.Contains(term)));
        }

        if (query.IsActive is bool active)
            q = q.Where(u => u.IsActive == active);

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            var roleName = CanonicalRole(query.Role);
            var roleId = await _db.Roles.Where(r => r.Name == roleName).Select(r => r.Id).FirstOrDefaultAsync();
            q = q.Where(u => _db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == roleId));
        }

        var total = await q.CountAsync();
        var users = await q
            .OrderBy(u => u.FullName).ThenBy(u => u.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var rolesByUser = await LoadRolesAsync(users.Select(u => u.Id).ToList());
        var now = _clock.GetUtcNow();

        var items = users
            .Select(u => ToDto(u, rolesByUser.TryGetValue(u.Id, out var roles) ? roles : new List<string>(), now))
            .ToList();

        return new PagedResult<UserDto> { Items = items, Total = total, Page = page, PageSize = pageSize };
    }

    public async Task<UserDto> GetAsync(string id)
    {
        var user = await FindAsync(id);
        return await ToDtoAsync(user);
    }

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync()
    {
        var counts = await _db.UserRoles
            .Join(_db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
            .GroupBy(name => name)
            .Select(g => new { Name = g.Key, Total = g.Count() })
            .ToListAsync();

        return Roles.All
            .Select(role => new RoleDto
            {
                Name = role,
                UserCount = counts.Where(c => c.Name == role).Select(c => c.Total).FirstOrDefault()
            })
            .ToList();
    }

    // ------------------------------------------------------------------ write

    public async Task<UserDto> CreateAsync(CreateUserRequest request)
    {
        var role = CanonicalRole(request.Role);
        var email = request.Email.Trim();

        if (await _users.FindByEmailAsync(email) is not null)
            throw new ConflictException("An account with this email already exists.");

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = request.FullName.Trim(),
            IsActive = true,
            CreatedAtUtc = _clock.GetUtcNow().UtcDateTime
        };

        var created = await _users.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            throw created.ToValidationException();

        var added = await _users.AddToRoleAsync(user, role);
        if (!added.Succeeded)
            throw added.ToValidationException();

        return await ToDtoAsync(user);
    }

    public async Task<UserDto> UpdateAsync(string id, UpdateUserRequest request)
    {
        var user = await FindAsync(id);
        var email = request.Email.Trim();

        var other = await _users.FindByEmailAsync(email);
        if (other is not null && other.Id != user.Id)
            throw new ConflictException("Another account already uses this email.");

        user.FullName = request.FullName.Trim();
        var updated = await _users.UpdateAsync(user);
        if (!updated.Succeeded)
            throw updated.ToValidationException();

        if (!string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            var emailResult = await _users.SetEmailAsync(user, email);
            if (!emailResult.Succeeded)
                throw emailResult.ToValidationException();

            // The email is also the login name.
            var nameResult = await _users.SetUserNameAsync(user, email);
            if (!nameResult.Succeeded)
                throw nameResult.ToValidationException();
        }

        return await ToDtoAsync(user);
    }

    public async Task<UserDto> AssignRoleAsync(string id, string role, string adminUserId)
    {
        if (id == adminUserId)
            throw new ConflictException("You cannot change your own role. Ask another Super Admin.");

        var roleName = CanonicalRole(role);
        var user = await FindAsync(id);

        var current = await _users.GetRolesAsync(user);

        var toRemove = current.Where(r => r != roleName).ToList();
        if (toRemove.Count > 0)
        {
            var removed = await _users.RemoveFromRolesAsync(user, toRemove);
            if (!removed.Succeeded)
                throw removed.ToValidationException();
        }

        if (!current.Contains(roleName))
        {
            var added = await _users.AddToRoleAsync(user, roleName);
            if (!added.Succeeded)
                throw added.ToValidationException();
        }

        return await ToDtoAsync(user);
    }

    public async Task<UserDto> SetActiveAsync(string id, bool isActive, string adminUserId)
    {
        if (!isActive && id == adminUserId)
            throw new ConflictException("You cannot deactivate your own account.");

        var user = await FindAsync(id);
        user.IsActive = isActive;

        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
            throw result.ToValidationException();

        return await ToDtoAsync(user);
    }

    public async Task<string> ResetPasswordAsync(string id, string adminUserId)
    {
        if (id == adminUserId)
            throw new ConflictException("Use \"change password\" for your own account.");

        var user = await FindAsync(id);
        var temporaryPassword = GenerateTemporaryPassword();

        // One atomic update: the new hash replaces the old one, and any lockout is cleared.
        user.PasswordHash = _users.PasswordHasher.HashPassword(user, temporaryPassword);
        user.AccessFailedCount = 0;
        user.LockoutEnd = null;

        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
            throw result.ToValidationException();

        await _users.UpdateSecurityStampAsync(user);

        // The password is returned once to the admin and is never logged or stored in readable form.
        return temporaryPassword;
    }

    public async Task<UserDto> UnlockAsync(string id)
    {
        var user = await FindAsync(id);

        var unlocked = await _users.SetLockoutEndDateAsync(user, null);
        if (!unlocked.Succeeded)
            throw unlocked.ToValidationException();

        await _users.ResetAccessFailedCountAsync(user);
        return await ToDtoAsync(user);
    }

    // ------------------------------------------------------------------ helpers

    private async Task<ApplicationUser> FindAsync(string id) =>
        await _users.FindByIdAsync(id) ?? throw new NotFoundException("User not found.");

    private static string CanonicalRole(string? role)
    {
        var match = Roles.All.FirstOrDefault(r => string.Equals(r, role?.Trim(), StringComparison.OrdinalIgnoreCase));
        return match ?? throw new AppValidationException("role", $"Role must be one of: {string.Join(", ", Roles.All)}.");
    }

    private async Task<Dictionary<string, List<string>>> LoadRolesAsync(List<string> userIds)
    {
        var pairs = await _db.UserRoles
            .Where(ur => userIds.Contains(ur.UserId))
            .Join(_db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, r.Name })
            .ToListAsync();

        return pairs
            .GroupBy(p => p.UserId)
            .ToDictionary(g => g.Key, g => g.Select(p => p.Name ?? string.Empty).OrderBy(n => n).ToList());
    }

    private async Task<UserDto> ToDtoAsync(ApplicationUser user)
    {
        var roles = await _users.GetRolesAsync(user);
        return ToDto(user, roles.OrderBy(r => r).ToList(), _clock.GetUtcNow());
    }

    private static UserDto ToDto(ApplicationUser u, IReadOnlyList<string> roles, DateTimeOffset now)
    {
        var locked = u.LockoutEnd.HasValue && u.LockoutEnd.Value > now;

        return new UserDto
        {
            Id = u.Id,
            FullName = u.FullName,
            Email = u.Email ?? string.Empty,
            PhoneNumber = u.PhoneNumber,
            Roles = roles,
            IsActive = u.IsActive,
            CreatedAtUtc = u.CreatedAtUtc,
            IsLockedOut = locked,
            LockoutEndUtc = locked ? u.LockoutEnd!.Value.UtcDateTime : null
        };
    }

    /// <summary>14 random characters with at least one capital letter, one lowercase letter and one digit. Look-alike characters are left out.</summary>
    private static string GenerateTemporaryPassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnpqrstuvwxyz";
        const string digits = "23456789";
        const string all = upper + lower + digits;

        var chars = new List<char> { Pick(upper), Pick(lower), Pick(digits) };
        while (chars.Count < 14)
            chars.Add(Pick(all));

        // Shuffle so the guaranteed characters are not always at the front.
        for (var i = chars.Count - 1; i > 0; i--)
        {
            var j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string(chars.ToArray());
    }

    private static char Pick(string set) => set[RandomNumberGenerator.GetInt32(set.Length)];
}
