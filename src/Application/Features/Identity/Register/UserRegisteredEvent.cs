using MediatR;

namespace Application.Features.Identity.Register;

public sealed record UserRegisteredEvent(Guid UserId) : INotification;
