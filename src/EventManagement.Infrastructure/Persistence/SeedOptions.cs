namespace EventManagement.Infrastructure.Persistence;

/// <summary>
/// Bound from the "Seed" configuration section. Emails may live in appsettings.json;
/// passwords must come from user-secrets or environment variables, never from source control.
/// If a password is not provided, that account is simply not created.
/// </summary>
public class SeedOptions
{
    public string AdminEmail { get; set; } = "admin@example.com";
    public string? AdminPassword { get; set; }

    public string OrganiserEmail { get; set; } = "organiser@example.com";
    public string ParticipantEmail { get; set; } = "participant@example.com";

    /// <summary>Password for the demo Organiser and Participant accounts. Leave empty to skip demo data.</summary>
    public string? DemoPassword { get; set; }
}
