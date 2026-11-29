using EventManagement.Domain.Entities;
using EventManagement.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EventManagement.Infrastructure.Persistence.Configurations;

public class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.UserId).IsRequired().HasMaxLength(450);
        builder.Property(b => b.Status).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasOne(b => b.Event)
            .WithMany(e => e.Bookings)
            .HasForeignKey(b => b.EventId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // No duplicate registrations: one CONFIRMED booking per user per event.
        // Cancelled rows are ignored by the filter, so a user can re-book after cancelling
        // and the cancelled row stays in the history.
        builder.HasIndex(b => new { b.EventId, b.UserId })
            .IsUnique()
            .HasFilter("[Status] = 'Confirmed'")
            .HasDatabaseName("UX_Bookings_Event_User_Confirmed");

        // Speeds up "my bookings".
        builder.HasIndex(b => new { b.UserId, b.BookedAtUtc });
    }
}
