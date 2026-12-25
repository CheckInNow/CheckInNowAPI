using System.Net;
using System.Net.Http.Json;
using Application.Features.Conferences.GetStatistics;
using Domain.Constants;
using FluentAssertions;

namespace IntegrationTests.Features.Conferences;

[Collection(nameof(IntegrationTestCollection))]
public sealed class GetConferenceStatisticsTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Statistics_Should_Return_Null_Average_For_Session_Without_Ratings()
    {
        // Arrange
        var organizer = await factory.CreateUserAsync(Roles.Organizer);
        var start = DateTimeOffset.UtcNow.AddDays(-2);
        var conference = TestData.Conference(organizer.Id, start, start.AddDays(1));
        var room = TestData.Room(conference.Id);
        var speaker = TestData.Speaker(conference.Id);
        var session = TestData.Session(conference.Id, room.Id, speaker.Id, start.AddHours(1), start.AddHours(2));
        await factory.ExecuteDbAsync(async db =>
        {
            db.AddRange(conference, room, speaker, session);
            await db.SaveChangesAsync(Ct);
        });

        var client = factory.CreateAuthorizedClient(organizer.AccessToken);

        // Act
        var response = await client.GetAsync($"/api/conferences/{conference.Id}/statistics", Ct);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var statistics = await response.Content.ReadFromJsonAsync<ConferenceStatisticsResponse>(Ct);
        var sessionStatistics = statistics!.Sessions.Should().ContainSingle().Subject;
        sessionStatistics.AverageRating.Should().BeNull();
        sessionStatistics.RatingsCount.Should().Be(0);
    }
}
