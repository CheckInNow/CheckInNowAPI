using System.Text.Json;
using Application.Abstractions.Messaging;
using Domain.Entities;
using Infrastructure.Persistence;
using MediatR;

namespace Infrastructure.Outbox;

public sealed class DatabaseDomainEventQueue(AppDbContext context) : IDomainEventQueue
{
    public void Enqueue(INotification domainEvent)
    {
        var eventType = domainEvent.GetType();
        var now = DateTimeOffset.UtcNow;

        context.OutboxMessages.Add(new OutboxMessage
        {
            Type = OutboxEventTypes.GetName(eventType),
            Payload = JsonSerializer.Serialize(domainEvent, eventType),
            OccurredAt = now,
            NextAttemptAt = now
        });
    }
}
