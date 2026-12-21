using Application.Features.Conferences.Delete;
using Application.Features.Conferences.DeleteOnBan;
using Application.Features.Users.Ban;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistence;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.UnitTests.Features.Conferences;

public sealed class DeleteConferencesOnUserBannedHandlerTests
{
    private static readonly Guid OrganizerId = Guid.NewGuid();

    private readonly IPublisher _publisher = Substitute.For<IPublisher>();

    [Fact]
    public async Task Handle_Should_Soft_Delete_Active_Conferences_Of_The_Organizer()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var first = await SeedConferenceAsync(dbContext, OrganizerId, "First");
        var second = await SeedConferenceAsync(dbContext, OrganizerId, "Second");
        var foreign = await SeedConferenceAsync(dbContext, Guid.NewGuid(), "Foreign");
        var handler = CreateHandler(dbContext);

        // Act
        await handler.Handle(new UserBannedEvent(OrganizerId), TestContext.Current.CancellationToken);

        // Assert
        first.DeletedAt.Should().NotBeNull();
        second.DeletedAt.Should().NotBeNull();
        foreign.DeletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Handle_Should_Publish_ConferenceCancelledEvent_For_Each_Deleted_Conference()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var first = await SeedConferenceAsync(dbContext, OrganizerId, "First");
        var second = await SeedConferenceAsync(dbContext, OrganizerId, "Second");
        var handler = CreateHandler(dbContext);

        // Act
        await handler.Handle(new UserBannedEvent(OrganizerId), TestContext.Current.CancellationToken);

        // Assert
        await _publisher.Received(2).Publish(Arg.Any<ConferenceCancelledEvent>(), Arg.Any<CancellationToken>());
        await _publisher.Received(1).Publish(
            Arg.Is<ConferenceCancelledEvent>(e => e.ConferenceId == first.Id), Arg.Any<CancellationToken>());
        await _publisher.Received(1).Publish(
            Arg.Is<ConferenceCancelledEvent>(e => e.ConferenceId == second.Id), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_Delete_Ongoing_Conference()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var ongoing = await SeedConferenceAsync(dbContext, OrganizerId, "Ongoing", DateTimeOffset.UtcNow.AddHours(-2));
        var handler = CreateHandler(dbContext);

        // Act
        await handler.Handle(new UserBannedEvent(OrganizerId), TestContext.Current.CancellationToken);

        // Assert
        ongoing.DeletedAt.Should().NotBeNull();
        await _publisher.Received(1).Publish(
            Arg.Is<ConferenceCancelledEvent>(e => e.ConferenceId == ongoing.Id), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_Keep_Finished_Conferences()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var past = await SeedConferenceAsync(dbContext, OrganizerId, "Past", DateTimeOffset.UtcNow.AddDays(-30));
        var handler = CreateHandler(dbContext);

        // Act
        await handler.Handle(new UserBannedEvent(OrganizerId), TestContext.Current.CancellationToken);

        // Assert
        past.DeletedAt.Should().BeNull();
        await _publisher.DidNotReceive().Publish(Arg.Any<ConferenceCancelledEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_Skip_Already_Deleted_Conferences()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var deletedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var conference = await SeedConferenceAsync(dbContext, OrganizerId, "Deleted");
        conference.DeletedAt = deletedAt;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = CreateHandler(dbContext);

        // Act
        await handler.Handle(new UserBannedEvent(OrganizerId), TestContext.Current.CancellationToken);

        // Assert
        conference.DeletedAt.Should().Be(deletedAt);
        await _publisher.DidNotReceive().Publish(Arg.Any<ConferenceCancelledEvent>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_Should_Do_Nothing_When_User_Has_No_Conferences()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var foreign = await SeedConferenceAsync(dbContext, Guid.NewGuid(), "Foreign");
        var handler = CreateHandler(dbContext);

        // Act
        await handler.Handle(new UserBannedEvent(OrganizerId), TestContext.Current.CancellationToken);

        // Assert
        foreign.DeletedAt.Should().BeNull();
        await _publisher.DidNotReceive().Publish(Arg.Any<ConferenceCancelledEvent>(), Arg.Any<CancellationToken>());
    }

    private DeleteConferencesOnUserBannedHandler CreateHandler(AppDbContext dbContext) =>
        new(dbContext, _publisher, NullLogger<DeleteConferencesOnUserBannedHandler>.Instance, new TestCacheService());

    private static async Task<Conference> SeedConferenceAsync(
        AppDbContext dbContext,
        Guid organizerId,
        string name,
        DateTimeOffset? startDate = null)
    {
        var start = startDate ?? new DateTimeOffset(2027, 5, 10, 9, 0, 0, TimeSpan.Zero);
        var conference = new Conference
        {
            Name = name,
            Description = "Description",
            StartDate = start,
            EndDate = start.AddHours(32),
            Location = "Legnica",
            ParticipantLimit = 100,
            OrganizerId = organizerId
        };
        dbContext.Conferences.Add(conference);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        return conference;
    }
}
