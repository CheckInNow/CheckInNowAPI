using Application.Abstractions.Identity;
using Application.Features.Conferences.Update;
using Domain.Common;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistence;
using NSubstitute;
using static Application.UnitTests.Features.Sessions.SessionTestData;

namespace Application.UnitTests.Features.Conferences;

public sealed class UpdateConferenceCommandHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly DateTimeOffset Start = new(2027, 5, 10, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset End = new(2027, 5, 11, 17, 0, 0, TimeSpan.Zero);

    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    public UpdateConferenceCommandHandlerTests()
    {
        _currentUser.UserId.Returns(OwnerId);
    }

    [Fact]
    public async Task Handle_Should_Update_Only_Provided_Fields()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var handler = new UpdateConferenceCommandHandler(dbContext, _currentUser, new TestCacheService());
        var command = Command(conference.Id) with { Name = "New name", ParticipantLimit = 50 };

        // Act
        var result = await handler.Handle(command, TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var updated = dbContext.Conferences.Single();
        updated.Name.Should().Be("New name");
        updated.ParticipantLimit.Should().Be(50);
        updated.Description.Should().Be("Old description");
        updated.Location.Should().Be("Old location");
        updated.StartDate.Should().Be(Start);
        updated.EndDate.Should().Be(End);
    }

    [Fact]
    public async Task Handle_Should_Clear_Description_When_Empty_String_Is_Provided()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var handler = new UpdateConferenceCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(Command(conference.Id) with { Description = "" }, TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        dbContext.Conferences.Single().Description.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_Current_User_Is_Not_The_Owner()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        _currentUser.UserId.Returns(Guid.NewGuid());
        var handler = new UpdateConferenceCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(Command(conference.Id) with { Name = "Hacked" }, TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        dbContext.Conferences.Single().Name.Should().Be("Old name");
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Conference_Does_Not_Exist()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var handler = new UpdateConferenceCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(Command(Guid.NewGuid()), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Conference_Is_Deleted()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        conference.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new UpdateConferenceCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(Command(conference.Id) with { Name = "New" }, TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
    }

    [Fact]
    public async Task Handle_Should_Fail_When_New_Start_Date_Is_After_Existing_End_Date()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var handler = new UpdateConferenceCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(Command(conference.Id) with { StartDate = End.AddDays(1) }, TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Validation);
        dbContext.Conferences.Single().StartDate.Should().Be(Start);
    }

    [Fact]
    public async Task Handle_Should_Return_Conflict_When_New_Start_Date_Is_After_A_Session_Starts()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceWithSessionAsync(dbContext);
        var handler = new UpdateConferenceCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(
            Command(conference.Id) with { StartDate = At(10, 30), Name = "New name" }, TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("Conference.SessionsOutOfRange");
        var unchanged = dbContext.Conferences.Single();
        unchanged.StartDate.Should().Be(Start);
        unchanged.Name.Should().Be("Old name");
    }

    [Fact]
    public async Task Handle_Should_Return_Conflict_When_New_End_Date_Is_Before_A_Session_Ends()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceWithSessionAsync(dbContext);
        var handler = new UpdateConferenceCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(Command(conference.Id) with { EndDate = At(10, 30) }, TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Conference.SessionsOutOfRange");
        dbContext.Conferences.Single().EndDate.Should().Be(End);
    }

    [Fact]
    public async Task Handle_Should_Allow_Shrinking_Dates_When_Sessions_Still_Fit()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceWithSessionAsync(dbContext);
        var handler = new UpdateConferenceCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(
            Command(conference.Id) with { StartDate = At(10), EndDate = At(11) }, TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var updated = dbContext.Conferences.Single();
        updated.StartDate.Should().Be(At(10));
        updated.EndDate.Should().Be(At(11));
    }

    [Fact]
    public async Task Handle_Should_Ignore_Deleted_Sessions_When_Checking_Dates()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceWithSessionAsync(dbContext);
        var session = dbContext.Sessions.Single();
        session.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new UpdateConferenceCommandHandler(dbContext, _currentUser, new TestCacheService());

        // Act
        var result = await handler.Handle(Command(conference.Id) with { StartDate = At(12) }, TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        dbContext.Conferences.Single().StartDate.Should().Be(At(12));
    }

    private static async Task<Conference> SeedConferenceWithSessionAsync(AppDbContext dbContext)
    {
        var conference = await SeedConferenceAsync(dbContext);
        var room = await SeedRoomAsync(dbContext, conference.Id);
        var speaker = await SeedSpeakerAsync(dbContext, conference.Id);
        await SeedSessionAsync(dbContext, conference, room, speaker, At(10), At(11));
        return conference;
    }

    private static UpdateConferenceCommand Command(Guid id) => new(id, null, null, null, null, null, null);

    private static async Task<Conference> SeedConferenceAsync(AppDbContext dbContext)
    {
        var conference = new Conference
        {
            Name = "Old name",
            Description = "Old description",
            StartDate = Start,
            EndDate = End,
            Location = "Old location",
            ParticipantLimit = 100,
            OrganizerId = OwnerId
        };
        dbContext.Conferences.Add(conference);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        return conference;
    }
}
