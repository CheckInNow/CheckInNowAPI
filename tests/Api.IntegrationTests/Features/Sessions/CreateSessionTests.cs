using System.Net;
using System.Net.Http.Json;
using Api.Requests.Sessions;
using Domain.Constants;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Features.Sessions;

[Collection(nameof(IntegrationTestCollection))]
public sealed class CreateSessionTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Concurrent_Overlapping_Sessions_In_The_Same_Room_Should_Create_Only_One()
    {
        // Arrange
        const int requestCount = 5;
        var organizer = await factory.CreateUserAsync(Roles.Organizer);
        var start = DateTimeOffset.UtcNow.AddDays(10);
        var conference = TestData.Conference(organizer.Id, start, start.AddDays(1));
        var room = TestData.Room(conference.Id);
        var speakers = Enumerable.Range(0, requestCount).Select(_ => TestData.Speaker(conference.Id)).ToList();
        await factory.ExecuteDbAsync(async db =>
        {
            db.Conferences.Add(conference);
            db.Rooms.Add(room);
            db.Speakers.AddRange(speakers);
            await db.SaveChangesAsync(Ct);
        });

        var client = factory.CreateAuthorizedClient(organizer.AccessToken);

        // Act
        var responses = await Task.WhenAll(speakers.Select(speaker =>
            client.PostAsJsonAsync(
                $"/api/conferences/{conference.Id}/sessions",
                new CreateSessionRequest("Overlapping session", null, start.AddHours(1), start.AddHours(2), room.Id, speaker.Id),
                Ct)));

        // Assert
        responses.Count(r => r.StatusCode == HttpStatusCode.Created).Should().Be(1);
        responses.Count(r => r.StatusCode == HttpStatusCode.BadRequest).Should().Be(requestCount - 1);
        var sessions = await factory.ExecuteDbAsync(db =>
            db.Sessions.CountAsync(s => s.RoomId == room.Id, Ct));
        sessions.Should().Be(1);
    }
}
