using MediatR;

namespace Application.Features.Conferences.Delete;

public sealed record ConferenceCancelledEvent(Guid ConferenceId) : INotification;
