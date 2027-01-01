using Application.Abstractions.Messaging;
using Application.Features.Conferences.Delete;
using Application.Features.Conferences.SendCancellationEmails;
using Domain.Entities;
using Infrastructure.Persistence;
using NSubstitute;

namespace Application.UnitTests.Features.Conferences;

public sealed class QueueCancellationEmailsHandlerTests
{
    private readonly IDomainEventQueue _domainEventQueue = Substitute.For<IDomainEventQueue>();

    [Fact]
    public async Task Handle_Should_Add_One_Email_Per_Registration()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext, "Conf");
        var other = await SeedConferenceAsync(dbContext, "Other");
        var jan = await SeedUserAsync(dbContext, "Jan", "jan@example.com");
        var anna = await SeedUserAsync(dbContext, "Anna", "anna@example.com");
        await SeedRegistrationAsync(dbContext, conference, jan);
        await SeedRegistrationAsync(dbContext, conference, anna);
        await SeedRegistrationAsync(dbContext, other, jan);
        var handler = new QueueCancellationEmailsHandler(dbContext, _domainEventQueue);

        // Act
        await handler.Handle(new ConferenceCancelledEvent(conference.Id), TestContext.Current.CancellationToken);

        // Assert
        _domainEventQueue.Received(2).Add(Arg.Any<CancellationEmailRequestedEvent>());
        _domainEventQueue.Received(1).Add(new CancellationEmailRequestedEvent(conference.Id, jan.Id));
        _domainEventQueue.Received(1).Add(new CancellationEmailRequestedEvent(conference.Id, anna.Id));
    }

    [Fact]
    public async Task Handle_Should_Add_Nothing_When_Conference_Has_No_Registrations()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext, "Conf");
        var handler = new QueueCancellationEmailsHandler(dbContext, _domainEventQueue);

        // Act
        await handler.Handle(new ConferenceCancelledEvent(conference.Id), TestContext.Current.CancellationToken);

        // Assert
        _domainEventQueue.DidNotReceive().Add(Arg.Any<CancellationEmailRequestedEvent>());
    }

    private static async Task<Conference> SeedConferenceAsync(AppDbContext dbContext, string name)
    {
        var conference = new Conference
        {
            Name = name,
            Description = "Description",
            StartDate = new DateTimeOffset(2027, 5, 10, 9, 0, 0, TimeSpan.Zero),
            EndDate = new DateTimeOffset(2027, 5, 11, 17, 0, 0, TimeSpan.Zero),
            Location = "Legnica",
            ParticipantLimit = 100,
            OrganizerId = Guid.NewGuid()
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

    private static async Task SeedRegistrationAsync(AppDbContext dbContext, Conference conference, ApplicationUser user)
    {
        dbContext.Registrations.Add(new Registration { ConferenceId = conference.Id, UserId = user.Id });
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
