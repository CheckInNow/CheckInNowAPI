using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Application.Features.Conferences.SendCancellationEmails;
using Application.Features.Identity.Register;
using Domain.Constants;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.BackgroundServices;
using Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace IntegrationTests.Features.Outbox;

[Collection(nameof(IntegrationTestCollection))]
public sealed class OutboxTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Registration_Should_Save_Event_To_Outbox_And_Send_Confirmation_Email()
    {
        // Arrange
        var email = $"register-{Guid.NewGuid():N}@test.dev";
        var client = factory.CreateClient();

        // Act
        var response = await client.PostAsJsonAsync("/api/identity/register", new
        {
            FirstName = "Jan",
            LastName = "Kowalski",
            Email = email,
            Password = "Password123!",
            ConfirmPassword = "Password123!"
        }, Ct);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var userId = await factory.ExecuteDbAsync(db => db.Users
            .Where(u => u.Email == email)
            .Select(u => u.Id)
            .SingleAsync(Ct));

        await ApiFactory.WaitUntilAsync(() => Task.FromResult(factory.EmailSender.Receivers.Contains(email)));

        var typeName = OutboxEventTypes.GetName(typeof(UserRegisteredEvent));
        var messages = await factory.ExecuteDbAsync(db => db.OutboxMessages
            .Where(m => m.Type == typeName)
            .ToListAsync(Ct));
        var message = messages.Single(m => JsonSerializer.Deserialize<UserRegisteredEvent>(m.Payload)!.UserId == userId);
        message.ProcessedAt.Should().NotBeNull();
        factory.EmailSender.Receivers.Should().ContainSingle(receiver => receiver == email);
    }

    [Fact]
    public async Task Failed_Message_Should_Be_Scheduled_For_Retry_With_Error()
    {
        // Arrange
        var message = new OutboxMessage
        {
            Type = "Unknown",
            Payload = "{}",
            OccurredAt = DateTimeOffset.UtcNow,
            NextAttemptAt = DateTimeOffset.UtcNow
        };
        await factory.ExecuteDbAsync(async db =>
        {
            db.OutboxMessages.Add(message);
            await db.SaveChangesAsync(Ct);
        });

        // Act
        await ApiFactory.WaitUntilAsync(() => factory.ExecuteDbAsync(db => db.OutboxMessages
            .AnyAsync(m => m.Id == message.Id && m.Attempts == 1, Ct)));

        // Assert
        var saved = await factory.ExecuteDbAsync(db => db.OutboxMessages.SingleAsync(m => m.Id == message.Id, Ct));
        saved.ProcessedAt.Should().BeNull();
        saved.Error.Should().Contain("Unknown");
        saved.NextAttemptAt.Should().BeAfter(DateTimeOffset.UtcNow.AddSeconds(30));

        await Task.Delay(TimeSpan.FromSeconds(1), Ct);
        var attemptsAfterDelay = await factory.ExecuteDbAsync(db => db.OutboxMessages
            .Where(m => m.Id == message.Id)
            .Select(m => m.Attempts)
            .SingleAsync(Ct));
        attemptsAfterDelay.Should().Be(1);
    }

    [Fact]
    public async Task Failed_Message_Should_Not_Be_Retried_After_Max_Attempts()
    {
        // Arrange
        var message = new OutboxMessage
        {
            Type = "Unknown",
            Payload = "{}",
            OccurredAt = DateTimeOffset.UtcNow,
            NextAttemptAt = DateTimeOffset.UtcNow,
            Attempts = 4
        };
        await factory.ExecuteDbAsync(async db =>
        {
            db.OutboxMessages.Add(message);
            await db.SaveChangesAsync(Ct);
        });

        await ApiFactory.WaitUntilAsync(() => factory.ExecuteDbAsync(db => db.OutboxMessages
            .AnyAsync(m => m.Id == message.Id && m.Attempts == 5, Ct)));

        // Act
        await factory.ExecuteDbAsync(db => db.OutboxMessages
            .Where(m => m.Id == message.Id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(m => m.NextAttemptAt, DateTimeOffset.UtcNow), Ct));
        await Task.Delay(TimeSpan.FromSeconds(1), Ct);

        // Assert
        var saved = await factory.ExecuteDbAsync(db => db.OutboxMessages.SingleAsync(m => m.Id == message.Id, Ct));
        saved.Attempts.Should().Be(5);
        saved.ProcessedAt.Should().BeNull();
        saved.Error.Should().NotBeNull();
    }

    [Fact]
    public async Task Concurrent_Processors_Should_Process_Each_Message_Once()
    {
        // Arrange
        var users = new List<TestUser>();
        for (var i = 0; i < 20; i++)
        {
            users.Add(await factory.CreateUserAsync());
        }

        var emails = await factory.ExecuteDbAsync(async db =>
        {
            var userIds = users.Select(u => u.Id).ToList();

            foreach (var userId in userIds)
            {
                db.OutboxMessages.Add(new OutboxMessage
                {
                    Type = OutboxEventTypes.GetName(typeof(UserRegisteredEvent)),
                    Payload = JsonSerializer.Serialize(new UserRegisteredEvent(userId)),
                    OccurredAt = DateTimeOffset.UtcNow,
                    NextAttemptAt = DateTimeOffset.UtcNow
                });
            }

            await db.SaveChangesAsync(Ct);

            return await db.Users
                .Where(u => userIds.Contains(u.Id))
                .Select(u => u.Email!)
                .ToListAsync(Ct);
        });

        var processor = factory.Services.GetServices<IHostedService>().OfType<OutboxProcessingService>().Single();

        // Act
        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(async () =>
        {
            while (await processor.ProcessNextMessageAsync(Ct))
            {
            }
        }, Ct)));

        await ApiFactory.WaitUntilAsync(() => factory.ExecuteDbAsync(db => db.OutboxMessages
            .AllAsync(m => m.ProcessedAt != null || m.Type == "Unknown", Ct)));

        // Assert
        foreach (var email in emails)
        {
            factory.EmailSender.Receivers.Count(receiver => receiver == email).Should().Be(1);
        }
    }

    [Fact]
    public async Task Cancelling_Conference_Should_Send_One_Email_Per_Participant()
    {
        // Arrange
        var organizer = await factory.CreateUserAsync(Roles.Organizer);
        var (conference, emails) = await SeedConferenceWithParticipantsAsync(organizer.Id, participantCount: 3);
        var client = factory.CreateAuthorizedClient(organizer.AccessToken);

        // Act
        var response = await client.DeleteAsync($"/api/conferences/{conference.Id}", Ct);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await WaitForEmailsAsync(emails);
        foreach (var email in emails)
        {
            factory.EmailSender.Receivers.Count(receiver => receiver == email).Should().Be(1);
        }
    }

    [Fact]
    public async Task Banning_Organizer_Should_Cancel_Conferences_And_Email_Participants()
    {
        // Arrange
        var admin = await factory.CreateUserAsync(Roles.Admin);
        var organizer = await factory.CreateUserAsync(Roles.Organizer);
        var (conference, emails) = await SeedConferenceWithParticipantsAsync(organizer.Id, participantCount: 2);
        var client = factory.CreateAuthorizedClient(admin.AccessToken);

        // Act
        var response = await client.PostAsync($"/api/admin/users/{organizer.Id}/ban", null, Ct);

        // Assert
        response.IsSuccessStatusCode.Should().BeTrue();
        await WaitForEmailsAsync(emails);
        var deletedAt = await factory.ExecuteDbAsync(db => db.Conferences
            .Where(c => c.Id == conference.Id)
            .Select(c => c.DeletedAt)
            .SingleAsync(Ct));
        deletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Failed_Cancellation_Email_Should_Be_Retried_Only_For_Its_Recipient()
    {
        // Arrange
        var organizer = await factory.CreateUserAsync(Roles.Organizer);
        var (conference, emails) = await SeedConferenceWithParticipantsAsync(organizer.Id, participantCount: 3);
        var failing = emails[0];
        var others = emails.Skip(1).ToList();
        factory.EmailSender.FailNext(failing, times: 1);
        var client = factory.CreateAuthorizedClient(organizer.AccessToken);

        // Act
        await client.DeleteAsync($"/api/conferences/{conference.Id}", Ct);
        await WaitForEmailsAsync(others);

        var typeName = OutboxEventTypes.GetName(typeof(CancellationEmailRequestedEvent));
        await ApiFactory.WaitUntilAsync(() => factory.ExecuteDbAsync(db => db.OutboxMessages
            .AnyAsync(m => m.Type == typeName && m.Attempts == 1 && m.ProcessedAt == null, Ct)));

        await factory.ExecuteDbAsync(db => db.OutboxMessages
            .Where(m => m.Type == typeName && m.Attempts == 1 && m.ProcessedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(m => m.NextAttemptAt, DateTimeOffset.UtcNow), Ct));

        await WaitForEmailsAsync([failing]);

        // Assert
        foreach (var email in emails)
        {
            factory.EmailSender.Receivers.Count(receiver => receiver == email).Should().Be(1);
        }
    }

    private async Task<(Conference Conference, List<string> Emails)> SeedConferenceWithParticipantsAsync(Guid organizerId, int participantCount)
    {
        var participants = new List<TestUser>();
        for (var i = 0; i < participantCount; i++)
        {
            participants.Add(await factory.CreateUserAsync());
        }

        var start = DateTimeOffset.UtcNow.AddDays(10);
        var conference = TestData.Conference(organizerId, start, start.AddDays(1));

        var emails = await factory.ExecuteDbAsync(async db =>
        {
            db.Conferences.Add(conference);
            foreach (var participant in participants)
            {
                db.Registrations.Add(new Registration { ConferenceId = conference.Id, UserId = participant.Id });
            }

            await db.SaveChangesAsync(Ct);

            var participantIds = participants.Select(p => p.Id).ToList();
            return await db.Users
                .Where(u => participantIds.Contains(u.Id))
                .Select(u => u.Email!)
                .ToListAsync(Ct);
        });

        return (conference, emails);
    }

    private Task WaitForEmailsAsync(IEnumerable<string> emails) =>
        ApiFactory.WaitUntilAsync(() => Task.FromResult(emails.All(email => factory.EmailSender.Receivers.Contains(email))));
}
