using MediatR;

namespace Application.Abstractions.Messaging;

public interface IDomainEventQueue
{
    void Add(INotification domainEvent);
}
