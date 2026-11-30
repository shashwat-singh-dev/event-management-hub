using EventManagement.Domain.Constants;

namespace EventManagement.Api.Authorization;

public static class RoleGroups
{
    /// <summary>Roles allowed to manage events and categories.</summary>
    public const string Managers = $"{Roles.Organiser},{Roles.SuperAdmin}";
}
