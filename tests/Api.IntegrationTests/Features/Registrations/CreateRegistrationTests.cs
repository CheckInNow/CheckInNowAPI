using System.Net;
using Domain.Constants;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Features.Registrations;

[Collection(nameof(IntegrationTestCollection))]
public sealed class CreateRegistrationTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Concurrent_Registrations_Should_Not_Exceed_Participant_Limit()
    {
        // Arrange
        const int participantLimit = 3;
        const int requestCount = 10;
        var organizer = await factory.CreateUserAsync(Roles.Organizer);
        var start = DateTimeOffset.UtcNow.AddDays(30);
        var conference = TestData.Conference(organizer.Id, start, start.AddDays(1), participantLimit);
        await factory.ExecuteDbAsync(async db =>
        {
            db.Conferences.Add(conference);
            await db.SaveChangesAsync(Ct);
        });

        var clients = new List<HttpClient>();
        for (var i = 0; i < requestCount; i++)
        {
            var participant = await factory.CreateUserAsync();
            clients.Add(factory.CreateAuthorizedClient(participant.AccessToken));
        }

        // Act
        var responses = await Task.WhenAll(clients.Select(client =>
            client.PostAsync($"/api/conferences/{conference.Id}/registrations", null, Ct)));

        // Assert
        responses.Count(r => r.StatusCode == HttpStatusCode.Created).Should().Be(participantLimit);
        responses.Count(r => r.StatusCode == HttpStatusCode.Conflict).Should().Be(requestCount - participantLimit);
        var registrations = await factory.ExecuteDbAsync(db =>
            db.Registrations.CountAsync(r => r.ConferenceId == conference.Id, Ct));
        registrations.Should().Be(participantLimit);
    }
}
