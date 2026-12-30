using System.Text.Json;
using Application.Features.Identity.Register;
using MediatR;

namespace Infrastructure.Outbox;

public static class OutboxEventTypes
{
    private static readonly Dictionary<string, Type> TypesByName = new()
    {
        ["UserRegistered"] = typeof(UserRegisteredEvent)
    };

    private static readonly Dictionary<Type, string> NamesByType =
        TypesByName.ToDictionary(pair => pair.Value, pair => pair.Key);

    public static string GetName(Type eventType)
    {
        if (!NamesByType.TryGetValue(eventType, out var name))
        {
            throw new InvalidOperationException($"Event type '{eventType.Name}' is not registered in the outbox.");
        }

        return name;
    }

    public static INotification Deserialize(string name, string payload)
    {
        if (!TypesByName.TryGetValue(name, out var eventType))
        {
            throw new InvalidOperationException($"Outbox message type '{name}' is not registered.");
        }

        var domainEvent = JsonSerializer.Deserialize(payload, eventType);

        if (domainEvent is not INotification notification)
        {
            throw new InvalidOperationException($"Outbox message payload of type '{name}' could not be deserialized.");
        }

        return notification;
    }
}
