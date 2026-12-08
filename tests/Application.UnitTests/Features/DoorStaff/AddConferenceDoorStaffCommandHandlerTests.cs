using Application.Abstractions.Identity;
using Application.Features.DoorStaff.Add;
using Application.UnitTests.Features.Identity;
using Domain.Common;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using NSubstitute;
using NSubstitute.ReturnsExtensions;

namespace Application.UnitTests.Features.DoorStaff;

public sealed class AddConferenceDoorStaffCommandHandlerTests
{
    private const string StaffEmail = "staff@example.com";
    private static readonly Guid OwnerId = Guid.NewGuid();

    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly UserManager<ApplicationUser> _userManager = IdentityTestHelpers.CreateUserManager();
    private readonly ApplicationUser _staff = new()
    {
        Id = Guid.NewGuid(),
        FirstName = "Jan",
        LastName = "Kowalski",
        Email = StaffEmail,
        EmailConfirmed = true
    };

    public AddConferenceDoorStaffCommandHandlerTests()
    {
        _currentUser.UserId.Returns(OwnerId);
        _userManager.FindByEmailAsync(StaffEmail).Returns(_staff);
    }

    [Fact]
    public async Task Handle_Should_Add_User_As_Door_Staff()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var handler = CreateHandler(dbContext);

        // Act
        var result = await handler.Handle(new AddConferenceDoorStaffCommand(conference.Id, StaffEmail), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        var doorStaff = dbContext.ConferenceDoorStaff.Single();
        doorStaff.ConferenceId.Should().Be(conference.Id);
        doorStaff.UserId.Should().Be(_staff.Id);
    }

    [Fact]
    public async Task Handle_Should_Allow_The_Same_User_In_Another_Conference()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var first = await SeedConferenceAsync(dbContext);
        var second = await SeedConferenceAsync(dbContext);
        var handler = CreateHandler(dbContext);
        await handler.Handle(new AddConferenceDoorStaffCommand(first.Id, StaffEmail), TestContext.Current.CancellationToken);

        // Act
        var result = await handler.Handle(new AddConferenceDoorStaffCommand(second.Id, StaffEmail), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        dbContext.ConferenceDoorStaff.Should().HaveCount(2);
    }

    [Fact]
    public async Task Handle_Should_Return_Conflict_When_User_Is_Already_Door_Staff()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var handler = CreateHandler(dbContext);
        await handler.Handle(new AddConferenceDoorStaffCommand(conference.Id, StaffEmail), TestContext.Current.CancellationToken);

        // Act
        var result = await handler.Handle(new AddConferenceDoorStaffCommand(conference.Id, StaffEmail), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("DoorStaff.AlreadyAdded");
        dbContext.ConferenceDoorStaff.Should().HaveCount(1);
    }

    [Fact]
    public async Task Handle_Should_Return_Conflict_When_Owner_Adds_Themselves()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var owner = new ApplicationUser { Id = OwnerId, Email = "owner@example.com", EmailConfirmed = true };
        _userManager.FindByEmailAsync("owner@example.com").Returns(owner);
        var handler = CreateHandler(dbContext);

        // Act
        var result = await handler.Handle(new AddConferenceDoorStaffCommand(conference.Id, "owner@example.com"), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Conflict);
        result.Error.Code.Should().Be("DoorStaff.CannotAddOwner");
        dbContext.ConferenceDoorStaff.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Email_Is_Unknown()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        _userManager.FindByEmailAsync("unknown@example.com").ReturnsNull();
        var handler = CreateHandler(dbContext);

        // Act
        var result = await handler.Handle(new AddConferenceDoorStaffCommand(conference.Id, "unknown@example.com"), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        dbContext.ConferenceDoorStaff.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Email_Is_Not_Confirmed()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        _staff.EmailConfirmed = false;
        var handler = CreateHandler(dbContext);

        // Act
        var result = await handler.Handle(new AddConferenceDoorStaffCommand(conference.Id, StaffEmail), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        dbContext.ConferenceDoorStaff.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_Current_User_Is_Not_The_Owner()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        _currentUser.UserId.Returns(Guid.NewGuid());
        var handler = CreateHandler(dbContext);

        // Act
        var result = await handler.Handle(new AddConferenceDoorStaffCommand(conference.Id, StaffEmail), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        dbContext.ConferenceDoorStaff.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Conference_Does_Not_Exist()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var handler = CreateHandler(dbContext);

        // Act
        var result = await handler.Handle(new AddConferenceDoorStaffCommand(Guid.NewGuid(), StaffEmail), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("Conference.NotFound");
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Conference_Is_Deleted()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        conference.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var handler = CreateHandler(dbContext);

        // Act
        var result = await handler.Handle(new AddConferenceDoorStaffCommand(conference.Id, StaffEmail), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        dbContext.ConferenceDoorStaff.Should().BeEmpty();
    }

    private AddConferenceDoorStaffCommandHandler CreateHandler(AppDbContext dbContext) =>
        new(dbContext, _currentUser, _userManager);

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
