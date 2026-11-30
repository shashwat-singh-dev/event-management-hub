using EventManagement.Domain.Entities;
using EventManagement.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventManagement.Infrastructure.Persistence.Configurations;

public class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        // CHECK constraints: the database itself refuses impossible data,
        // even if a bug in the application code tried to write it.
        builder.ToTable("Events", t =>
        {
            t.HasCheckConstraint("CK_Events_Capacity", "[Capacity] >= 1");
            t.HasCheckConstraint("CK_Events_ConfirmedCount", "[ConfirmedCount] >= 0 AND [ConfirmedCount] <= [Capacity]");
            t.HasCheckConstraint("CK_Events_EndAfterStart", "[EndTimeUtc] > [StartTimeUtc]");
        });

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Title).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Description).IsRequired().HasMaxLength(4000);
        builder.Property(e => e.Location).IsRequired().HasMaxLength(300);
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(e => e.OrganiserId).IsRequired().HasMaxLength(450);
        builder.Property(e => e.RowVersion).IsRowVersion();

        builder.HasOne(e => e.Category)
            .WithMany(c => c.Events)
            .HasForeignKey(e => e.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(e => e.OrganiserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Speeds up "published upcoming events" listing.
        builder.HasIndex(e => new { e.Status, e.StartTimeUtc });
    }
}
