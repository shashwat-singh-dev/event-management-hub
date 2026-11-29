using EventManagement.Application.Auth;
using EventManagement.Application.Common.Exceptions;
using EventManagement.Domain.Constants;
using EventManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace EventManagement.Infrastructure.Services;

public class AuthService : IAuthService
{
    private const string InvalidCredentials = "Invalid email or password.";

    private readonly UserManager<ApplicationUser> _users;
    private readonly ITokenService _tokens;

    public AuthService(UserManager<ApplicationUser> users, ITokenService tokens)
    {
        _users = users;
        _tokens = tokens;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var email = request.Email.Trim();

        if (await _users.FindByEmailAsync(email) is not null)
            throw new ConflictException("An account with this email already exists.");

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = request.FullName.Trim(),
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var result = await _users.CreateAsync(user, request.Password);
        if (!result.Succeeded)
        {
            var errors = result.Errors
                .GroupBy(e => e.Code)
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());
            throw new AppValidationException(errors);
        }

        // Security: public registration can only ever create a Participant.
        // Organisers and admins are created/promoted by a Super Admin.
        await _users.AddToRoleAsync(user, Roles.Participant);

        return await BuildResponseAsync(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var user = await _users.FindByEmailAsync(request.Email.Trim());

        // Same message for "no such user" and "wrong password" so attackers can't discover which emails exist.
        if (user is null || !user.IsActive)
            throw new UnauthorizedException(InvalidCredentials);

        if (await _users.IsLockedOutAsync(user))
            throw new UnauthorizedException("Too many failed attempts. Please try again later.");

        if (!await _users.CheckPasswordAsync(user, request.Password))
        {
            await _users.AccessFailedAsync(user);
            throw new UnauthorizedException(InvalidCredentials);
        }

        await _users.ResetAccessFailedCountAsync(user);
        return await BuildResponseAsync(user);
    }

    public async Task<UserInfo> GetCurrentUserAsync(string userId)
    {
        var user = await _users.FindByIdAsync(userId)
                   ?? throw new NotFoundException("User not found.");
        return await ToUserInfoAsync(user);
    }

    private async Task<AuthResponse> BuildResponseAsync(ApplicationUser user)
    {
        var info = await ToUserInfoAsync(user);
        var token = _tokens.CreateToken(user.Id, info.Email, info.FullName, info.Roles);

        return new AuthResponse
        {
            Token = token.Token,
            ExpiresAtUtc = token.ExpiresAtUtc,
            User = info
        };
    }

    private async Task<UserInfo> ToUserInfoAsync(ApplicationUser user)
    {
        var roles = await _users.GetRolesAsync(user);
        return new UserInfo
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Roles = roles.ToList()
        };
    }
}
