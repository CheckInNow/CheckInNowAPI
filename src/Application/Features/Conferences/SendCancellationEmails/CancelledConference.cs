namespace Application.Features.Conferences.SendCancellationEmails;

internal sealed record CancelledConference(
    Guid Id,
    string Name,
    DateTimeOffset StartDate,
    DateTimeOffset EndDate,
    string Location,
    List<CancelledConferenceParticipant> Participants);

internal sealed record CancelledConferenceParticipant(Guid UserId, string FirstName, string Email);
