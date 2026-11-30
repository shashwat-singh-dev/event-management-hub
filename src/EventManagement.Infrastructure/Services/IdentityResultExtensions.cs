using EventManagement.Application.Common.Exceptions;
using Microsoft.AspNetCore.Identity;

namespace EventManagement.Infrastructure.Services;

internal static class IdentityResultExtensions
{
    /// <summary>Turns a failed Identity result (for example "password too short") into our 400 validation error.</summary>
    public static AppValidationException ToValidationException(this IdentityResult result)
    {
        var errors = result.Errors
            .GroupBy(e => e.Code)
            .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());

        return new AppValidationException(errors);
    }
}
