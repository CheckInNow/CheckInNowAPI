using MediatR;

namespace Application.Features.Users.Ban;

public sealed record UserBannedEvent(Guid UserId) : INotification;
