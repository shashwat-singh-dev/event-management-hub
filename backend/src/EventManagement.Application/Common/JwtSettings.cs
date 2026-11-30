namespace EventManagement.Application.Common;

/// <summary>Bound from the "Jwt" section of configuration. SecretKey must come from user-secrets / environment, never from source control.</summary>
public class JwtSettings
{
    public string Issuer { get; set; } = "EventManagement.Api";
    public string Audience { get; set; } = "EventManagement.Client";
    public int ExpiryMinutes { get; set; } = 60;
    public string SecretKey { get; set; } = string.Empty;
}
