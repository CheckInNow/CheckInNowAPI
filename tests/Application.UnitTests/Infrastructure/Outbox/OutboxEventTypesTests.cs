using System.Text.Json;
using Application.Features.Conferences.Delete;
using Application.Features.Conferences.SendCancellationEmails;
using Application.Features.Identity.Register;
using Application.Features.Users.Ban;
using FluentAssertions;
using Infrastructure.Outbox;
using MediatR;

namespace Application.UnitTests.Infrastructure.Outbox;

public sealed class OutboxEventTypesTests
{
    private sealed record UnregisteredEvent : INotification;

    [Fact]
    public void Deserialize_Should_Return_Each_Registered_Event_Saved_With_Its_Name()
    {
        // Arrange
        List<INotification> domainEvents =
        [
            new UserRegisteredEvent(Guid.NewGuid()),
            new UserBannedEvent(Guid.NewGuid()),
            new ConferenceCancelledEvent(Guid.NewGuid()),
            new CancellationEmailRequestedEvent(Guid.NewGuid(), Guid.NewGuid())
        ];

        foreach (var domainEvent in domainEvents)
        {
            var name = OutboxEventTypes.GetName(domainEvent.GetType());
            var payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType());

            // Act
            var result = OutboxEventTypes.Deserialize(name, payload);

            // Assert
            result.Should().Be(domainEvent);
        }
    }

    [Fact]
    public void GetName_Should_Throw_When_Event_Type_Is_Not_Registered()
    {
        // Act
        var act = () => OutboxEventTypes.GetName(typeof(UnregisteredEvent));

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Deserialize_Should_Throw_When_Name_Is_Not_Registered()
    {
        // Act
        var act = () => OutboxEventTypes.Deserialize("Unknown", "{}");

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }
}
