using Application.Abstractions.Email;
using Application.Features.Conferences.Delete;
using Application.Features.Conferences.SendCancellationEmails;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistence;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Application.UnitTests.Features.Conferences;

public sealed class SendCancellationEmailsHandlerTests
{
    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();

    [Fact]
    public async Task Handle_Should_Send_One_Email_Per_Registration()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext, Guid.NewGuid(), "Conf");
        var jan = await SeedUserAsync(dbContext, "Jan", "jan@example.com");
        var anna = await SeedUserAsync(dbContext, "Anna", "anna@example.com");
        await SeedRegistrationAsync(dbContext, conference, jan);
        await SeedRegistrationAsync(dbContext, conference, anna);
        var handler = CreateHandler(dbContext);

        // Act
        await handler.Handle(new ConferenceCancelledEvent(conference.Id), TestContext.Current.CancellationToken);

        // Assert
        await _emailSender.Received(2).SendEmailAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
        await _emailSender.Received(1).SendEmailAsync("jan@example.com", Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
        await _emailSender.Received(1).SendEmailAsync("anna@example.com", Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_Should_Send_Emails_For_A_Deleted_Conference()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext, Guid.NewGuid(), "Conf");
        conference.DeletedAt = DateTimeOffset.UtcNow;
        var jan = await SeedUserAsync(dbContext, "Jan", "jan@example.com");
        await SeedRegistrationAsync(dbContext, conference, jan);
        var handler = CreateHandler(dbContext);

        // Act
        await handler.Handle(new ConferenceCancelledEvent(conference.Id), TestContext.Current.CancellationToken);

        // Assert
        await _emailSender.Received(1).SendEmailAsync("jan@example.com", Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_Should_Include_Conference_Details_And_Not_Mention_A_Ban()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext, Guid.NewGuid(), "DotNet Days");
        var jan = await SeedUserAsync(dbContext, "Jan", "jan@example.com");
        await SeedRegistrationAsync(dbContext, conference, jan);
        string? text = null;
        string? html = null;
        await _emailSender.SendEmailAsync(
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Do<string>(t => text = t),
            Arg.Do<string>(h => html = h));
        var handler = CreateHandler(dbContext);

        // Act
        await handler.Handle(new ConferenceCancelledEvent(conference.Id), TestContext.Current.CancellationToken);

        // Assert
        text.Should().Contain("DotNet Days").And.Contain("Legnica").And.Contain("10.05.2027 09:00").And.Contain("11.05.2027 17:00");
        html.Should().Contain("DotNet Days").And.Contain("Legnica");
        text.Should().NotContainEquivalentOf("ban");
        html.Should().NotContainEquivalentOf("ban");
    }

    [Fact]
    public async Task Handle_Should_Continue_When_An_Email_Fails()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext, Guid.NewGuid(), "Conf");
        var jan = await SeedUserAsync(dbContext, "Jan", "jan@example.com");
        var anna = await SeedUserAsync(dbContext, "Anna", "anna@example.com");
        await SeedRegistrationAsync(dbContext, conference, jan);
        await SeedRegistrationAsync(dbContext, conference, anna);
        _emailSender.SendEmailAsync("jan@example.com", Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
            .ThrowsAsync(new InvalidOperationException("SMTP down"));
        var handler = CreateHandler(dbContext);

        // Act
        var act = () => handler.Handle(new ConferenceCancelledEvent(conference.Id), TestContext.Current.CancellationToken);

        // Assert
        await act.Should().NotThrowAsync();
        await _emailSender.Received(1).SendEmailAsync("anna@example.com", Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_Should_Do_Nothing_When_Conference_Does_Not_Exist()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var handler = CreateHandler(dbContext);

        // Act
        var act = () => handler.Handle(new ConferenceCancelledEvent(Guid.NewGuid()), TestContext.Current.CancellationToken);

        // Assert
        await act.Should().NotThrowAsync();
        await _emailSender.DidNotReceive().SendEmailAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    private SendCancellationEmailsHandler CreateHandler(AppDbContext dbContext) =>
        new(dbContext, _emailSender, NullLogger<SendCancellationEmailsHandler>.Instance);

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
