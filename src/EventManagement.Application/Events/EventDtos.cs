using System.ComponentModel.DataAnnotations;
using EventManagement.Domain.Enums;

namespace EventManagement.Application.Events;

/// <summary>Used for both creating and updating an event. All times must be UTC (ISO 8601 ending in Z).</summary>
public class SaveEventRequest
{
    [Required, StringLength(200, MinimumLength = 3)]
    public string Title { get; set; } = string.Empty;

    [StringLength(4000)]
    public string Description { get; set; } = string.Empty;

    [Required, StringLength(300)]
    public string Location { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Please choose a category.")]
    public int CategoryId { get; set; }

    public DateTime StartTimeUtc { get; set; }
    public DateTime EndTimeUtc { get; set; }
    public DateTime? RegistrationDeadlineUtc { get; set; }

    [Range(1, 100000)]
    public int Capacity { get; set; }

    public bool WaitlistEnabled { get; set; }
}

public class EventQuery
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
    public bool OnlyAvailable { get; set; }

    /// <summary>Only used by the organiser/admin "manage" list.</summary>
    public EventStatus? Status { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 12;
}

public class EventSummaryDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public DateTime StartTimeUtc { get; set; }
    public DateTime EndTimeUtc { get; set; }
    public int Capacity { get; set; }
    public int ConfirmedCount { get; set; }
    public int SeatsLeft { get; set; }
    public bool WaitlistEnabled { get; set; }
    public EventStatus Status { get; set; }
    public string OrganiserId { get; set; } = string.Empty;

    /// <summary>Filled in only for the manage list.</summary>
    public string? OrganiserName { get; set; }
}

public class EventDetailDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public DateTime StartTimeUtc { get; set; }
    public DateTime EndTimeUtc { get; set; }
    public DateTime? RegistrationDeadlineUtc { get; set; }
    public int Capacity { get; set; }
    public int ConfirmedCount { get; set; }
    public int SeatsLeft { get; set; }
    public bool IsFull { get; set; }
    public bool WaitlistEnabled { get; set; }
    public EventStatus Status { get; set; }

    /// <summary>True when the event is published and the registration deadline (or start time) has not passed.</summary>
    public bool IsRegistrationOpen { get; set; }

    public string OrganiserId { get; set; } = string.Empty;
    public string OrganiserName { get; set; } = string.Empty;

    /// <summary>True when the caller is the owning organiser or a Super Admin (UI uses this to show edit buttons).</summary>
    public bool CanManage { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
