using Application.Abstractions.Caching;
using Application.Abstractions.Identity;
using Application.Features.Conferences.Create;
using Application.Features.Conferences.Update;
using Application.Features.Rooms.Create;
using Application.Features.Sessions.Delete;
using FluentAssertions;
using NSubstitute;
using static Application.UnitTests.Features.Sessions.SessionTestData;

namespace Application.UnitTests.Features.Caching;

public sealed class CacheInvalidationTests
{
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly TestCacheService _cache = new();

    public CacheInvalidationTests()
    {
        _currentUser.UserId.Returns(OwnerId);
    }

    [Fact]
    public async Task CreateConference_Should_Invalidate_Conference_List()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var handler = new CreateConferenceCommandHandler(dbContext, _currentUser, _cache);
        var command = new CreateConferenceCommand("Conf", null, ConferenceStart, ConferenceEnd, "Legnica", 100);

        // Act
        var result = await handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _cache.RemovedTags.Should().Equal(CacheTags.Conferences);
    }

    [Fact]
    public async Task UpdateConference_Should_Invalidate_Conference_List_And_Conference_Data()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var handler = new UpdateConferenceCommandHandler(dbContext, _currentUser, _cache);

        // Act
        var result = await handler.Handle(
            new UpdateConferenceCommand(conference.Id, "New name", null, null, null, null, null),
            TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _cache.RemovedTags.Should().BeEquivalentTo([CacheTags.Conferences, CacheTags.Conference(conference.Id)]);
    }

    [Fact]
    public async Task CreateRoom_Should_Invalidate_Conference_Data()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var handler = new CreateRoomCommandHandler(dbContext, _currentUser, _cache);

        // Act
        var result = await handler.Handle(new CreateRoomCommand(conference.Id, "Room B", 50), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _cache.RemovedTags.Should().Equal(CacheTags.Conference(conference.Id));
    }

    [Fact]
    public async Task DeleteSession_Should_Invalidate_Conference_Data()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var room = await SeedRoomAsync(dbContext, conference.Id);
        var speaker = await SeedSpeakerAsync(dbContext, conference.Id);
        var session = await SeedSessionAsync(dbContext, conference, room, speaker, At(10), At(11));
        var handler = new DeleteSessionCommandHandler(dbContext, _currentUser, _cache);

        // Act
        var result = await handler.Handle(new DeleteSessionCommand(conference.Id, session.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _cache.RemovedTags.Should().Equal(CacheTags.Conference(conference.Id));
    }

    [Fact]
    public async Task Failed_Command_Should_Not_Invalidate_Cache()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        _currentUser.UserId.Returns(Guid.NewGuid());
        var handler = new CreateRoomCommandHandler(dbContext, _currentUser, _cache);

        // Act
        var result = await handler.Handle(new CreateRoomCommand(conference.Id, "Room B", 50), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        _cache.RemovedTags.Should().BeEmpty();
    }
}
