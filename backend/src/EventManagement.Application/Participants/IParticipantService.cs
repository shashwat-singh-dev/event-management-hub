using EventManagement.Application.Common;

namespace EventManagement.Application.Participants;

public interface IParticipantService
{
    /// <summary>Registrations for an event. Only the owning organiser or a Super Admin may call this.</summary>
    Task<PagedResult<ParticipantDto>> GetParticipantsAsync(int eventId, ParticipantQuery query, Actor actor);

    /// <summary>Records Present/Absent for confirmed bookings. Calling it again changes an earlier mark. Returns how many bookings were updated.</summary>
    Task<int> MarkAttendanceAsync(int eventId, MarkAttendanceRequest request, Actor actor);

    /// <summary>All registrations as a CSV file.</summary>
    Task<FileExport> ExportParticipantsCsvAsync(int eventId, Actor actor);
}
