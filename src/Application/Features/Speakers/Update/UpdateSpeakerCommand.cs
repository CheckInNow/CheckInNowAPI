using Application.Abstractions.Messaging;

namespace Application.Features.Speakers.Update;

public sealed record UpdateSpeakerCommand(
    Guid ConferenceId,
    Guid SpeakerId,
    string? FirstName,
    string? LastName,
    string? Bio) : ICommand;
