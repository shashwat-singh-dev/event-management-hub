using EventManagement.Domain.Constants;
using EventManagement.Domain.Entities;
using EventManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace EventManagement.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, SeedOptions options)
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;

        var db = sp.GetRequiredService<AppDbContext>();
        var roleManager = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = sp.GetRequiredService<UserManager<ApplicationUser>>();
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        // Applies any migrations that have not been applied yet (does nothing if the database is up to date).
        await db.Database.MigrateAsync();

        // 1. Roles
        foreach (var role in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        // 2. Users
        await EnsureUserAsync(userManager, logger, options.AdminEmail, "System Administrator",
            options.AdminPassword, Roles.SuperAdmin, "Seed:AdminPassword");

        var organiser = await EnsureUserAsync(userManager, logger, options.OrganiserEmail, "Demo Organiser",
            options.DemoPassword, Roles.Organiser, "Seed:DemoPassword");

        await EnsureUserAsync(userManager, logger, options.ParticipantEmail, "Demo Participant",
            options.DemoPassword, Roles.Participant, "Seed:DemoPassword");

        // 3. Categories
        if (!await db.Categories.AnyAsync())
        {
            db.Categories.AddRange(
                new Category { Name = "Technology", Description = "Talks and sessions on software and technology" },
                new Category { Name = "Workshop", Description = "Hands-on practical sessions" },
                new Category { Name = "Seminar", Description = "Expert-led seminars" },
                new Category { Name = "Networking", Description = "Meet and connect with colleagues" },
                new Category { Name = "Sports & Wellness", Description = "Fitness and well-being activities" },
                new Category { Name = "Cultural", Description = "Cultural and social celebrations" });
            await db.SaveChangesAsync();
        }

        // 4. Demo events (only if there are none yet and a demo organiser exists)
        if (organiser is not null && !await db.Events.AnyAsync())
        {
            var categories = await db.Categories.ToDictionaryAsync(c => c.Name);
            var now = DateTime.UtcNow;

            DateTime At(int days, int hour) => now.Date.AddDays(days).AddHours(hour);

            Event Make(string title, string description, string location, string category,
                int days, int hour, int durationHours, int capacity, bool waitlist, bool publish)
            {
                var ev = Event.Create(title, description, location, categories[category].Id,
                    At(days, hour), At(days, hour).AddHours(durationHours), null,
                    capacity, waitlist, organiser.Id, now);
                if (publish) ev.Publish(now);
                return ev;
            }

            db.Events.AddRange(
                Make("Azure Cloud Fundamentals Workshop",
                    "A hands-on introduction to deploying web apps and databases on Microsoft Azure.",
                    "Conference Room A", "Workshop", 7, 10, 3, 40, true, true),
                Make("Intro to React and ASP.NET Core",
                    "Build a small full-stack app step by step. Very limited seats - good for testing the waitlist.",
                    "Innovation Lab", "Technology", 10, 9, 4, 3, true, true),
                Make("Leadership Seminar: Communicating with Impact",
                    "Practical techniques for clear, confident communication at work.",
                    "Main Auditorium", "Seminar", 14, 11, 2, 100, false, true),
                Make("Monthly Networking Mixer",
                    "An informal evening to meet colleagues from other teams.",
                    "Cafeteria Lounge", "Networking", 5, 13, 2, 60, false, true),
                Make("Morning Yoga and Wellness Session",
                    "Start the day with a guided yoga and breathing session.",
                    "Terrace Garden", "Sports & Wellness", 3, 4, 1, 25, true, true),
                Make("Annual Cultural Fest (Draft)",
                    "Planning in progress - not yet visible to participants.",
                    "Campus Grounds", "Cultural", 30, 9, 6, 300, true, false));

            await db.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser?> EnsureUserAsync(
        UserManager<ApplicationUser> userManager, ILogger logger,
        string email, string fullName, string? password, string role, string settingName)
    {
        var user = await userManager.FindByEmailAsync(email);

        if (user is null)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("{Setting} is not set, so the account {Email} was not created.", settingName, email);
                return null;
            }

            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                IsActive = true,
                CreatedAtUtc = DateTime.UtcNow
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                logger.LogError("Could not create {Email}: {Errors}", email,
                    string.Join("; ", result.Errors.Select(e => e.Description)));
                return null;
            }
        }

        if (!await userManager.IsInRoleAsync(user, role))
            await userManager.AddToRoleAsync(user, role);

        return user;
    }
}
