namespace EventManagement.Application.Auth;

public interface ITokenService
{
    TokenResult CreateToken(string userId, string email, string fullName, IEnumerable<string> roles);
}
