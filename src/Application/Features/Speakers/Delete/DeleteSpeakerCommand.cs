using Application.Abstractions.Messaging;

namespace Application.Features.Speakers.Delete;

public sealed record DeleteSpeakerCommand(Guid ConferenceId, Guid SpeakerId) : ICommand;
