namespace Application.Features.Conferences.SendCancellationEmails;

public sealed record CancelledConference(
    Guid Id,
    string Name,
    DateTimeOffset StartDate,
    DateTimeOffset EndDate,
    string Location,
    List<CancelledConferenceParticipant> Participants);

public sealed record CancelledConferenceParticipant(Guid UserId, string FirstName, string Email);
