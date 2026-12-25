using Domain.Entities;

namespace IntegrationTests;

internal static class TestData
{
    public static Conference Conference(Guid organizerId, DateTimeOffset start, DateTimeOffset end, int participantLimit = 100) => new()
    {
        Name = $"Conference {Guid.NewGuid():N}",
        Description = "Integration test conference",
        StartDate = start,
        EndDate = end,
        Location = "Legnica",
        ParticipantLimit = participantLimit,
        OrganizerId = organizerId
    };

    public static Room Room(Guid conferenceId, string? name = null) => new()
    {
        ConferenceId = conferenceId,
        Name = name ?? $"Room {Guid.NewGuid():N}",
        Capacity = 50
    };

    public static Speaker Speaker(Guid conferenceId) => new()
    {
        ConferenceId = conferenceId,
        FirstName = "Jan",
        LastName = $"Speaker {Guid.NewGuid():N}"
    };

    public static Session Session(Guid conferenceId, Guid roomId, Guid speakerId, DateTimeOffset start, DateTimeOffset end) => new()
    {
        ConferenceId = conferenceId,
        RoomId = roomId,
        SpeakerId = speakerId,
        Title = "Integration test session",
        Description = "Integration test session",
        StartTime = start,
        EndTime = end
    };
}
