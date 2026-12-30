using Application.Abstractions.Email;
using Application.Features.Conferences.SendCancellationEmails;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistence;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace Application.UnitTests.Features.Conferences;

public sealed class SendCancellationEmailHandlerTests
{
    private readonly IEmailSender _emailSender = Substitute.For<IEmailSender>();

    [Fact]
    public async Task Handle_Should_Send_Email_To_Participant()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext, "Conf");
        var jan = await SeedUserAsync(dbContext, "Jan", "jan@example.com");
        var handler = CreateHandler(dbContext);

        // Act
        await handler.Handle(new CancellationEmailRequestedEvent(conference.Id, jan.Id), TestContext.Current.CancellationToken);

        // Assert
        await _emailSender.Received(1).SendEmailAsync("jan@example.com", Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_Should_Send_Email_For_A_Deleted_Conference()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext, "Conf");
        conference.DeletedAt = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        var jan = await SeedUserAsync(dbContext, "Jan", "jan@example.com");
        var handler = CreateHandler(dbContext);

        // Act
        await handler.Handle(new CancellationEmailRequestedEvent(conference.Id, jan.Id), TestContext.Current.CancellationToken);

        // Assert
        await _emailSender.Received(1).SendEmailAsync("jan@example.com", Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_Should_Include_Conference_Details_And_Not_Mention_A_Ban()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext, "DotNet Days");
        var jan = await SeedUserAsync(dbContext, "Jan", "jan@example.com");
        string? text = null;
        string? html = null;
        await _emailSender.SendEmailAsync(
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Do<string>(t => text = t),
            Arg.Do<string>(h => html = h));
        var handler = CreateHandler(dbContext);

        // Act
        await handler.Handle(new CancellationEmailRequestedEvent(conference.Id, jan.Id), TestContext.Current.CancellationToken);

        // Assert
        text.Should().Contain("DotNet Days").And.Contain("Legnica").And.Contain("10.05.2027 09:00").And.Contain("11.05.2027 17:00");
        html.Should().Contain("DotNet Days").And.Contain("Legnica");
        text.Should().NotContainEquivalentOf("ban");
        html.Should().NotContainEquivalentOf("ban");
    }

    [Fact]
    public async Task Handle_Should_Throw_When_Email_Sending_Fails()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext, "Conf");
        var jan = await SeedUserAsync(dbContext, "Jan", "jan@example.com");
        _emailSender.SendEmailAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>())
            .ThrowsAsync(new InvalidOperationException("SMTP down"));
        var handler = CreateHandler(dbContext);

        // Act
        var act = () => handler.Handle(new CancellationEmailRequestedEvent(conference.Id, jan.Id), TestContext.Current.CancellationToken);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Handle_Should_Do_Nothing_When_Conference_Does_Not_Exist()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var jan = await SeedUserAsync(dbContext, "Jan", "jan@example.com");
        var handler = CreateHandler(dbContext);

        // Act
        var act = () => handler.Handle(new CancellationEmailRequestedEvent(Guid.NewGuid(), jan.Id), TestContext.Current.CancellationToken);

        // Assert
        await act.Should().NotThrowAsync();
        await _emailSender.DidNotReceive().SendEmailAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    [Fact]
    public async Task Handle_Should_Do_Nothing_When_User_Does_Not_Exist()
    {
        // Arrange
        await using var dbContext = TestDbContextFactory.Create();
        var conference = await SeedConferenceAsync(dbContext, "Conf");
        var handler = CreateHandler(dbContext);

        // Act
        var act = () => handler.Handle(new CancellationEmailRequestedEvent(conference.Id, Guid.NewGuid()), TestContext.Current.CancellationToken);

        // Assert
        await act.Should().NotThrowAsync();
        await _emailSender.DidNotReceive().SendEmailAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>(), Arg.Any<string>());
    }

    private SendCancellationEmailHandler CreateHandler(AppDbContext dbContext) =>
        new(dbContext, _emailSender, NullLogger<SendCancellationEmailHandler>.Instance);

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
}
