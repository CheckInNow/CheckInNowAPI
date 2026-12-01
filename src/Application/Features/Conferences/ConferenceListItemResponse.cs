namespace Application.Features.Conferences;

public sealed record ConferenceListItemResponse(
    Guid Id, string Name, DateTimeOffset StartDate, DateTimeOffset EndDate,
    string Location, int ParticipantLimit);
