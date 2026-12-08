using Application.Abstractions.Identity;
using Application.Features.DoorStaff.Get;
using Domain.Common;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistence;
using NSubstitute;

namespace Application.UnitTests.Features.DoorStaff;

public sealed class GetConferenceDoorStaffQueryHandlerTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();

    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    public GetConferenceDoorStaffQueryHandlerTests()
    {
        _currentUser.UserId.Returns(OwnerId);
    }

    [Fact]
    public async Task Handle_Should_Return_Door_Staff_Of_The_Conference_Ordered_By_Added_Date()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var other = await SeedConferenceAsync(dbContext);
        var jan = await SeedUserAsync(dbContext, "Jan", "jan@example.com");
        var anna = await SeedUserAsync(dbContext, "Anna", "anna@example.com");
        var piotr = await SeedUserAsync(dbContext, "Piotr", "piotr@example.com");
        await SeedDoorStaffAsync(dbContext, conference, anna, new DateTimeOffset(2026, 12, 2, 0, 0, 0, TimeSpan.Zero));
        await SeedDoorStaffAsync(dbContext, conference, jan, new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero));
        await SeedDoorStaffAsync(dbContext, other, piotr, new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero));
        var handler = new GetConferenceDoorStaffQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetConferenceDoorStaffQuery(conference.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Select(s => s.Email).Should().Equal("jan@example.com", "anna@example.com");
        result.Value![0].UserId.Should().Be(jan.Id);
        result.Value![0].FirstName.Should().Be("Jan");
        result.Value![0].LastName.Should().Be("Kowalski");
    }

    [Fact]
    public async Task Handle_Should_Return_Empty_List_When_Conference_Has_No_Door_Staff()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        var handler = new GetConferenceDoorStaffQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetConferenceDoorStaffQuery(conference.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_Current_User_Is_Not_The_Owner()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext);
        _currentUser.UserId.Returns(Guid.NewGuid());
        var handler = new GetConferenceDoorStaffQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetConferenceDoorStaffQuery(conference.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_Conference_Does_Not_Exist()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var handler = new GetConferenceDoorStaffQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetConferenceDoorStaffQuery(Guid.NewGuid()), TestContext.Current.CancellationToken);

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
        var handler = new GetConferenceDoorStaffQueryHandler(dbContext, _currentUser);

        // Act
        var result = await handler.Handle(new GetConferenceDoorStaffQuery(conference.Id), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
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

    private static async Task<ApplicationUser> SeedUserAsync(AppDbContext dbContext, string firstName, string email)
    {
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            FirstName = firstName,
            LastName = "Kowalski",
            Email = email,
            UserName = email
        };
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        return user;
    }

    private static async Task SeedDoorStaffAsync(
        AppDbContext dbContext,
        Conference conference,
        ApplicationUser user,
        DateTimeOffset addedAt)
    {
        var doorStaff = new ConferenceDoorStaff { ConferenceId = conference.Id, UserId = user.Id };
        dbContext.ConferenceDoorStaff.Add(doorStaff);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);

        doorStaff.CreatedAt = addedAt;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
