using System.Text.Json;
using Application.Features.Identity.Register;
using FluentAssertions;
using Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;

namespace Application.UnitTests.Infrastructure.Outbox;

public sealed class DatabaseDomainEventQueueTests
{
    [Fact]
    public async Task Add_Should_Save_Event_As_Unprocessed_Message_Ready_To_Send()
    {
        // Arrange
        await using var context = TestDbContextFactory.Create();
        var queue = new DatabaseDomainEventQueue(context);
        var domainEvent = new UserRegisteredEvent(Guid.NewGuid());

        // Act
        queue.Add(domainEvent);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // Assert
        var message = await context.OutboxMessages.SingleAsync(TestContext.Current.CancellationToken);
        message.Type.Should().Be("UserRegistered");
        JsonSerializer.Deserialize<UserRegisteredEvent>(message.Payload).Should().Be(domainEvent);
        message.NextAttemptAt.Should().Be(message.OccurredAt);
        message.ProcessedAt.Should().BeNull();
        message.Attempts.Should().Be(0);
    }
}
