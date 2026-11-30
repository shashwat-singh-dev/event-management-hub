using System.Security.Claims;
using EventManagement.Application.Common;
using EventManagement.Application.Common.Exceptions;
using EventManagement.Domain.Constants;

namespace EventManagement.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>Returns the logged-in user's id (the JWT "sub" claim).</summary>
    public static string GetUserId(this ClaimsPrincipal user) =>
        user.FindFirst("sub")?.Value
        ?? throw new UnauthorizedException("The user id is missing from the token.");

    /// <summary>Describes the logged-in user for the service layer.</summary>
    public static Actor ToActor(this ClaimsPrincipal user) =>
        new(user.GetUserId(), user.IsInRole(Roles.SuperAdmin));

    /// <summary>Returns the actor if a valid token was sent, otherwise null (anonymous visitor).</summary>
    public static Actor? ToActorOrNull(this ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true ? user.ToActor() : null;
}
