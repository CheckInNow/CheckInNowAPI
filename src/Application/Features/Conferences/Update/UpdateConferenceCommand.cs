using Application.Abstractions.Messaging;

namespace Application.Features.Conferences.Update;

public sealed record UpdateConferenceCommand(
    Guid Id,
    string? Name,
    string? Description,
    DateTimeOffset? StartDate,
    DateTimeOffset? EndDate,
    string? Location,
    int? ParticipantLimit) : ICommand;
