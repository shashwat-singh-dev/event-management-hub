using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EventManagement.Infrastructure.Persistence;

/// <summary>
/// SQL Server returns DateTime values with Kind = Unspecified. This marks them as UTC when read,
/// so the API sends "...Z" timestamps and the browser shows the correct local time.
/// </summary>
public class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter() : base(
        v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc))
    {
    }
}
