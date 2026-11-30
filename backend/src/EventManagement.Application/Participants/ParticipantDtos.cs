using System.ComponentModel.DataAnnotations;
using EventManagement.Domain.Enums;

namespace EventManagement.Application.Participants;

public class ParticipantDto
{
    public int BookingId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public BookingStatus Status { get; set; }
    public DateTime BookedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }

    /// <summary>Null until the organiser marks attendance.</summary>
    public AttendanceStatus? AttendanceStatus { get; set; }
    public DateTime? AttendanceMarkedAtUtc { get; set; }
}

public class ParticipantQuery
{
    /// <summary>Leave empty to see every booking, or use Confirmed / Cancelled.</summary>
    public BookingStatus? Status { get; set; }

    /// <summary>Matches part of the participant's name or email.</summary>
    public string? Search { get; set; }

    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class AttendanceItem
{
    [Range(1, int.MaxValue)]
    public int BookingId { get; set; }

    [EnumDataType(typeof(AttendanceStatus))]
    public AttendanceStatus Status { get; set; }
}

public class MarkAttendanceRequest
{
    [Required, MinLength(1), MaxLength(500)]
    public List<AttendanceItem> Items { get; set; } = new();
}
