using EventManagement.Application.Common.Exceptions;
using EventManagement.Application.Profile;
using EventManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace EventManagement.Infrastructure.Services;

public class ProfileService : IProfileService
{
    private readonly UserManager<ApplicationUser> _users;

    public ProfileService(UserManager<ApplicationUser> users)
    {
        _users = users;
    }

    public async Task<ProfileDto> GetAsync(string userId)
    {
        var user = await FindAsync(userId);
        return await ToDtoAsync(user);
    }

    public async Task<ProfileDto> UpdateAsync(string userId, UpdateProfileRequest request)
    {
        var user = await FindAsync(userId);

        user.FullName = request.FullName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();

        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded)
            throw result.ToValidationException();

        return await ToDtoAsync(user);
    }

    public async Task ChangePasswordAsync(string userId, ChangePasswordRequest request)
    {
        if (request.CurrentPassword == request.NewPassword)
            throw new AppValidationException("newPassword", "The new password must be different from the current one.");

        var user = await FindAsync(userId);

        var result = await _users.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (result.Succeeded)
            return;

        if (result.Errors.Any(e => e.Code == "PasswordMismatch"))
            throw new AppValidationException("currentPassword", "The current password is incorrect.");

        throw result.ToValidationException();
    }

    private async Task<ApplicationUser> FindAsync(string userId) =>
        await _users.FindByIdAsync(userId) ?? throw new NotFoundException("User not found.");

    private async Task<ProfileDto> ToDtoAsync(ApplicationUser user)
    {
        var roles = await _users.GetRolesAsync(user);
        return new ProfileDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            PhoneNumber = user.PhoneNumber,
            Roles = roles.OrderBy(r => r).ToList(),
            CreatedAtUtc = user.CreatedAtUtc
        };
    }
}
