using EventManagement.Domain.Common;
using EventManagement.Domain.Entities;
using EventManagement.Domain.Enums;

namespace EventManagement.Tests.Domain;

public class EventTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    private static Event NewEvent(int capacity = 2, DateTime? deadline = null) =>
        Event.Create("Azure Workshop", "Hands-on lab", "Bhopal", 1,
            Now.AddDays(7), Now.AddDays(7).AddHours(3), deadline,
            capacity, waitlistEnabled: true, organiserId: "org-1", nowUtc: Now);

    [Fact]
    public void Create_WithValidData_StartsAsDraftWithNoBookings()
    {
        var ev = NewEvent(capacity: 50);

        Assert.Equal(EventStatus.Draft, ev.Status);
        Assert.Equal(0, ev.ConfirmedCount);
        Assert.Equal(50, ev.SeatsLeft);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Create_WithInvalidCapacity_Throws(int capacity)
    {
        Assert.Throws<DomainException>(() => NewEvent(capacity));
    }

    [Fact]
    public void Create_WithEndBeforeStart_Throws()
    {
        Assert.Throws<DomainException>(() =>
            Event.Create("Bad", "x", "Room 1", 1,
                Now.AddDays(2), Now.AddDays(1), null, 10, false, "org-1", Now));
    }

    [Fact]
    public void Create_WithStartInThePast_Throws()
    {
        Assert.Throws<DomainException>(() =>
            Event.Create("Bad", "x", "Room 1", 1,
                Now.AddDays(-1), Now.AddDays(1), null, 10, false, "org-1", Now));
    }

    [Fact]
    public void Publish_Draft_BecomesPublished()
    {
        var ev = NewEvent();
        ev.Publish(Now);
        Assert.Equal(EventStatus.Published, ev.Status);
    }

    [Fact]
    public void Publish_Twice_Throws()
    {
        var ev = NewEvent();
        ev.Publish(Now);
        Assert.Throws<DomainException>(() => ev.Publish(Now));
    }

    [Fact]
    public void ReserveSeat_UntilFull_ThenRejectsNextBooking()
    {
        var ev = NewEvent(capacity: 2);

        ev.ReserveSeat();
        ev.ReserveSeat();

        Assert.True(ev.IsFull);
        Assert.Throws<DomainException>(() => ev.ReserveSeat());
        Assert.Equal(2, ev.ConfirmedCount); // never goes above capacity
    }

    [Fact]
    public void ReleaseSeat_FreesASeat()
    {
        var ev = NewEvent(capacity: 1);
        ev.ReserveSeat();

        ev.ReleaseSeat();

        Assert.False(ev.IsFull);
        Assert.Equal(1, ev.SeatsLeft);
    }

    [Fact]
    public void ReleaseSeat_WhenNoBookings_Throws()
    {
        var ev = NewEvent();
        Assert.Throws<DomainException>(() => ev.ReleaseSeat());
    }

    [Fact]
    public void Update_CapacityBelowConfirmedBookings_Throws()
    {
        var ev = NewEvent(capacity: 5);
        ev.ReserveSeat();
        ev.ReserveSeat();
        ev.ReserveSeat();

        Assert.Throws<DomainException>(() =>
            ev.Update("Azure Workshop", "Hands-on lab", "Bhopal", 1,
                Now.AddDays(7), Now.AddDays(7).AddHours(3), null, 2, true, Now));
    }

    [Fact]
    public void Unpublish_WithBookings_Throws()
    {
        var ev = NewEvent();
        ev.Publish(Now);
        ev.ReserveSeat();

        Assert.Throws<DomainException>(() => ev.Unpublish(Now));
    }

    [Fact]
    public void Cancel_PublishedEvent_SetsCancelledAndBlocksRegistration()
    {
        var ev = NewEvent();
        ev.Publish(Now);

        ev.Cancel(Now);

        Assert.Equal(EventStatus.Cancelled, ev.Status);
        Assert.False(ev.IsOpenForRegistration(Now));
    }

    [Fact]
    public void IsOpenForRegistration_AfterDeadline_IsFalse()
    {
        var ev = NewEvent(deadline: Now.AddDays(2));
        ev.Publish(Now);

        Assert.True(ev.IsOpenForRegistration(Now.AddDays(1)));
        Assert.False(ev.IsOpenForRegistration(Now.AddDays(3)));
    }

    [Fact]
    public void IsOpenForRegistration_WhenDraft_IsFalse()
    {
        var ev = NewEvent();
        Assert.False(ev.IsOpenForRegistration(Now));
    }
}

public class BookingTests
{
    private static readonly DateTime Now = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_StartsConfirmed()
    {
        var booking = Booking.Create(1, "user-1", Now);

        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Equal(Now, booking.BookedAtUtc);
    }

    [Fact]
    public void Cancel_SetsCancelledAndTimestamp()
    {
        var booking = Booking.Create(1, "user-1", Now);

        booking.Cancel(Now.AddHours(1));

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Equal(Now.AddHours(1), booking.CancelledAtUtc);
    }

    [Fact]
    public void Cancel_Twice_Throws()
    {
        var booking = Booking.Create(1, "user-1", Now);
        booking.Cancel(Now);

        Assert.Throws<DomainException>(() => booking.Cancel(Now));
    }
}
