using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace EventManagement.Infrastructure.Persistence;

/// <summary>
/// Used only by the "dotnet ef" command-line tools (migrations).
/// Generating a migration does NOT connect to a database. "database update" does, and reads the
/// connection string from the EVENTMGMT_CONNECTION environment variable if it is set.
/// The fallback below has no password (Windows login to LocalDB), so it is not a secret.
/// </summary>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("EVENTMGMT_CONNECTION")
            ?? "Server=localhost;Database=EventManagementDb;Trusted_Connection=True;TrustServerCertificate=True";

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new AppDbContext(options);
    }
}
