using MediatR;

namespace Application.Features.Conferences.SendCancellationEmails;

public sealed record CancellationEmailRequestedEvent(Guid ConferenceId, Guid UserId) : INotification;
