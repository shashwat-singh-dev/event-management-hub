using EventManagement.Domain.Common;
using EventManagement.Domain.Enums;

namespace EventManagement.Domain.Entities;

public class Event
{
    private Event() { } // needed by EF Core; use Event.Create(...) in code

    public int Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Location { get; private set; } = string.Empty;

    public int CategoryId { get; private set; }
    public Category? Category { get; set; }

    public DateTime StartTimeUtc { get; private set; }
    public DateTime EndTimeUtc { get; private set; }
    public DateTime? RegistrationDeadlineUtc { get; private set; }

    public int Capacity { get; private set; }

    /// <summary>Number of confirmed bookings. Kept in sync by ReserveSeat/ReleaseSeat.</summary>
    public int ConfirmedCount { get; private set; }

    public bool WaitlistEnabled { get; private set; }
    public EventStatus Status { get; private set; } = EventStatus.Draft;

    /// <summary>Identity user id of the organiser who owns this event.</summary>
    public string OrganiserId { get; private set; } = string.Empty;

    public DateTime CreatedAtUtc { get; private set; }
    public DateTime? UpdatedAtUtc { get; private set; }

    /// <summary>Concurrency token: stops two people grabbing the last seat at the same time.</summary>
    public byte[] RowVersion { get; set; } = [];

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
    public ICollection<WaitlistEntry> WaitlistEntries { get; set; } = new List<WaitlistEntry>();

    public int SeatsLeft => Capacity - ConfirmedCount;
    public bool IsFull => ConfirmedCount >= Capacity;

    public static Event Create(
        string title, string description, string location, int categoryId,
        DateTime startTimeUtc, DateTime endTimeUtc, DateTime? registrationDeadlineUtc,
        int capacity, bool waitlistEnabled, string organiserId, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(organiserId))
            throw new DomainException("An event must have an organiser.");

        Validate(title, location, startTimeUtc, endTimeUtc, registrationDeadlineUtc, capacity, nowUtc);

        return new Event
        {
            Title = title.Trim(),
            Description = description?.Trim() ?? string.Empty,
            Location = location.Trim(),
            CategoryId = categoryId,
            StartTimeUtc = startTimeUtc,
            EndTimeUtc = endTimeUtc,
            RegistrationDeadlineUtc = registrationDeadlineUtc,
            Capacity = capacity,
            WaitlistEnabled = waitlistEnabled,
            OrganiserId = organiserId,
            Status = EventStatus.Draft,
            CreatedAtUtc = nowUtc
        };
    }

    public void Update(
        string title, string description, string location, int categoryId,
        DateTime startTimeUtc, DateTime endTimeUtc, DateTime? registrationDeadlineUtc,
        int capacity, bool waitlistEnabled, DateTime nowUtc)
    {
        if (Status is EventStatus.Cancelled or EventStatus.Completed)
            throw new DomainException("Cancelled or completed events cannot be edited.");

        Validate(title, location, startTimeUtc, endTimeUtc, registrationDeadlineUtc, capacity, nowUtc);

        if (capacity < ConfirmedCount)
            throw new DomainException(
                $"Capacity cannot be lower than the {ConfirmedCount} seats already booked.");

        Title = title.Trim();
        Description = description?.Trim() ?? string.Empty;
        Location = location.Trim();
        CategoryId = categoryId;
        StartTimeUtc = startTimeUtc;
        EndTimeUtc = endTimeUtc;
        RegistrationDeadlineUtc = registrationDeadlineUtc;
        Capacity = capacity;
        WaitlistEnabled = waitlistEnabled;
        UpdatedAtUtc = nowUtc;
    }

    public void Publish(DateTime nowUtc)
    {
        if (Status != EventStatus.Draft)
            throw new DomainException("Only draft events can be published.");
        if (StartTimeUtc <= nowUtc)
            throw new DomainException("An event that has already started cannot be published.");

        Status = EventStatus.Published;
        UpdatedAtUtc = nowUtc;
    }

    public void Unpublish(DateTime nowUtc)
    {
        if (Status != EventStatus.Published)
            throw new DomainException("Only published events can be unpublished.");
        if (ConfirmedCount > 0)
            throw new DomainException("An event with bookings cannot be unpublished. Cancel it instead.");

        Status = EventStatus.Draft;
        UpdatedAtUtc = nowUtc;
    }

    public void Cancel(DateTime nowUtc)
    {
        if (Status is EventStatus.Cancelled or EventStatus.Completed)
            throw new DomainException("This event is already cancelled or completed.");

        Status = EventStatus.Cancelled;
        UpdatedAtUtc = nowUtc;
    }

    public void Complete(DateTime nowUtc)
    {
        if (Status != EventStatus.Published)
            throw new DomainException("Only published events can be completed.");

        Status = EventStatus.Completed;
        UpdatedAtUtc = nowUtc;
    }

    public bool IsOpenForRegistration(DateTime nowUtc)
    {
        if (Status != EventStatus.Published) return false;
        var closesAt = RegistrationDeadlineUtc ?? StartTimeUtc;
        return nowUtc < closesAt;
    }

    public void ReserveSeat()
    {
        if (IsFull)
            throw new DomainException("This event is full.");
        ConfirmedCount++;
    }

    public void ReleaseSeat()
    {
        if (ConfirmedCount <= 0)
            throw new DomainException("There are no booked seats to release.");
        ConfirmedCount--;
    }

    private static void Validate(
        string title, string location, DateTime startTimeUtc, DateTime endTimeUtc,
        DateTime? registrationDeadlineUtc, int capacity, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Title is required.");
        if (string.IsNullOrWhiteSpace(location))
            throw new DomainException("Location is required.");
        if (capacity < 1 || capacity > 100_000)
            throw new DomainException("Capacity must be between 1 and 100000.");
        if (startTimeUtc <= nowUtc)
            throw new DomainException("Start time must be in the future.");
        if (endTimeUtc <= startTimeUtc)
            throw new DomainException("End time must be after the start time.");
        if (registrationDeadlineUtc is not null && registrationDeadlineUtc > startTimeUtc)
            throw new DomainException("Registration deadline cannot be after the event starts.");
    }
}
