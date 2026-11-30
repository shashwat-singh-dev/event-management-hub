using EventManagement.Domain.Entities;
using EventManagement.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventManagement.Infrastructure.Persistence.Configurations;

public class WaitlistEntryConfiguration : IEntityTypeConfiguration<WaitlistEntry>
{
    public void Configure(EntityTypeBuilder<WaitlistEntry> builder)
    {
        builder.ToTable("WaitlistEntries");
        builder.HasKey(w => w.Id);

        builder.Property(w => w.UserId).IsRequired().HasMaxLength(450);
        builder.Property(w => w.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasOne(w => w.Event)
            .WithMany(e => e.WaitlistEntries)
            .HasForeignKey(w => w.EventId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(w => w.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // A user can be waiting only once per event.
        builder.HasIndex(w => new { w.EventId, w.UserId })
            .IsUnique()
            .HasFilter("[Status] = 'Waiting'")
            .HasDatabaseName("UX_Waitlist_Event_User_Waiting");

        // First come, first served: the queue is ordered by JoinedAtUtc.
        builder.HasIndex(w => new { w.EventId, w.JoinedAtUtc });
    }
}
