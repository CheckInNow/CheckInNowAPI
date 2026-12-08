using Application.Abstractions.Identity;
using Application.Features.DoorStaff.Delete;
using Domain.Common;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistence;
using NSubstitute;

namespace Application.UnitTests.Features.DoorStaff;

public sealed class DeleteConferenceDoorStaffCommandHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();

    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    public DeleteConferenceDoorStaffCommandHandlerTests()
    {
        _currentUser.UserId.Returns(OwnerId);
    }

    [Fact]
    public async Task Handle_Should_Remove_Door_Staff()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var staffId = Guid.NewGuid();
        await SeedDoorStaffAsync(dbContext, conference.Id, staffId);
        var handler = new DeleteConferenceDoorStaffCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new DeleteConferenceDoorStaffCommand(conference.Id, staffId), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        dbContext.ConferenceDoorStaff.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Remove_Door_Staff_Only_From_The_Given_Conference()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var other = await SeedConferenceAsync(dbContext);
        var staffId = Guid.NewGuid();
        await SeedDoorStaffAsync(dbContext, conference.Id, staffId);
        await SeedDoorStaffAsync(dbContext, other.Id, staffId);
        var handler = new DeleteConferenceDoorStaffCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new DeleteConferenceDoorStaffCommand(conference.Id, staffId), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        dbContext.ConferenceDoorStaff.Single().ConferenceId.Should().Be(other.Id);
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_User_Is_Not_Door_Staff()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var handler = new DeleteConferenceDoorStaffCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new DeleteConferenceDoorStaffCommand(conference.Id, Guid.NewGuid()), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("DoorStaff.NotFound");
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_Current_User_Is_Not_The_Owner()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var staffId = Guid.NewGuid();
        await SeedDoorStaffAsync(dbContext, conference.Id, staffId);
        _currentUser.UserId.Returns(Guid.NewGuid());
        var handler = new DeleteConferenceDoorStaffCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new DeleteConferenceDoorStaffCommand(conference.Id, staffId), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        dbContext.ConferenceDoorStaff.Should().ContainSingle();
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Conference_Is_Deleted()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var staffId = Guid.NewGuid();
        await SeedDoorStaffAsync(dbContext, conference.Id, staffId);
        conference.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = new DeleteConferenceDoorStaffCommandHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new DeleteConferenceDoorStaffCommand(conference.Id, staffId), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Conference.NotFound");
    }

    private static async Task SeedDoorStaffAsync(AppDbContext dbContext, Guid conferenceId, Guid userId)
    {
        dbContext.ConferenceDoorStaff.Add(new ConferenceDoorStaff { ConferenceId = conferenceId, UserId = userId });
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<Conference> SeedConferenceAsync(AppDbContext dbContext)
    {
        var conference = new Conference
        {
            Name = "Conf",
            Description = "Description",
            StartDate = new DateTimeOffset(2027, 5, 10, 9, 0, 0, TimeSpan.Zero),
            EndDate = new DateTimeOffset(2027, 5, 11, 17, 0, 0, TimeSpan.Zero),
            Location = "Legnica",
            ParticipantLimit = 100,
            OrganizerId = OwnerId
        };
        dbContext.Conferences.Add(conference);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        return conference;
    }
}
