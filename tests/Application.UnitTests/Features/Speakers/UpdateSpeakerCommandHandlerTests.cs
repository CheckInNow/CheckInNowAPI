using Application.Abstractions.Identity;
using Application.Features.Speakers.Update;
using Domain.Common;
using FluentAssertions;
using NSubstitute;
using static Application.UnitTests.Features.Sessions.SessionTestData;

namespace Application.UnitTests.Features.Speakers;

public sealed class UpdateSpeakerCommandHandlerTests
{
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    public UpdateSpeakerCommandHandlerTests()
    {
        _currentUser.UserId.Returns(OwnerId);
    }

    [Fact]
    public async Task Handle_Should_Update_Only_Provided_Fields()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var speaker = await SeedSpeakerAsync(dbContext, conference.Id);
        speaker.Bio = "Old bio";
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new UpdateSpeakerCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(
            new UpdateSpeakerCommand(conference.Id, speaker.Id, "Anna", null, null), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        speaker.FirstName.Should().Be("Anna");
        speaker.LastName.Should().Be("Kowalski");
        speaker.Bio.Should().Be("Old bio");
    }

    [Fact]
    public async Task Handle_Should_Update_All_Fields()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var speaker = await SeedSpeakerAsync(dbContext, conference.Id);
        var handler = new UpdateSpeakerCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(
            new UpdateSpeakerCommand(conference.Id, speaker.Id, "Anna", "Nowak", "New bio"), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        speaker.FirstName.Should().Be("Anna");
        speaker.LastName.Should().Be("Nowak");
        speaker.Bio.Should().Be("New bio");
    }

    [Fact]
    public async Task Handle_Should_Clear_Bio_When_Empty_String_Is_Provided()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var speaker = await SeedSpeakerAsync(dbContext, conference.Id);
        speaker.Bio = "Old bio";
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new UpdateSpeakerCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(
            new UpdateSpeakerCommand(conference.Id, speaker.Id, null, null, ""), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        speaker.Bio.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_Current_User_Is_Not_The_Owner()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var speaker = await SeedSpeakerAsync(dbContext, conference.Id);
        _currentUser.UserId.Returns(Guid.NewGuid());
        var handler = new UpdateSpeakerCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(
            new UpdateSpeakerCommand(conference.Id, speaker.Id, "Anna", null, null), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        speaker.FirstName.Should().Be("Jan");
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Speaker_Does_Not_Exist()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var handler = new UpdateSpeakerCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(
            new UpdateSpeakerCommand(conference.Id, Guid.NewGuid(), "Anna", null, null), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Speaker.NotFound");
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Speaker_Is_Deleted()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var speaker = await SeedSpeakerAsync(dbContext, conference.Id);
        speaker.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new UpdateSpeakerCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(
            new UpdateSpeakerCommand(conference.Id, speaker.Id, "Anna", null, null), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Speaker_Belongs_To_Another_Conference()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var other = await SeedConferenceAsync(dbContext);
        var foreignSpeaker = await SeedSpeakerAsync(dbContext, other.Id);
        var handler = new UpdateSpeakerCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(
            new UpdateSpeakerCommand(conference.Id, foreignSpeaker.Id, "Anna", null, null), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        foreignSpeaker.FirstName.Should().Be("Jan");
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Conference_Is_Deleted()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var speaker = await SeedSpeakerAsync(dbContext, conference.Id);
        conference.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new UpdateSpeakerCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(
            new UpdateSpeakerCommand(conference.Id, speaker.Id, "Anna", null, null), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }
}
