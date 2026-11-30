namespace EventManagement.Application.Common;

/// <summary>Who is performing the action: the logged-in user's id and whether they are a Super Admin.</summary>
public record Actor(string UserId, bool IsAdmin);
