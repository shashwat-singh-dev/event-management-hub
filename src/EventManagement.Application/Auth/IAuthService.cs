namespace EventManagement.Application.Auth;

public interface IAuthService
{
    /// <summary>Public sign-up. Always creates a Participant account.</summary>
    Task<AuthResponse> RegisterAsync(RegisterRequest request);

    Task<AuthResponse> LoginAsync(LoginRequest request);

    Task<UserInfo> GetCurrentUserAsync(string userId);
}
