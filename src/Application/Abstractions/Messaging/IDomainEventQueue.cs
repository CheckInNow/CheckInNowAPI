using MediatR;

namespace Application.Abstractions.Messaging;

public interface IDomainEventQueue
{
    void Enqueue(INotification domainEvent);
}
