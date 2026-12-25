using System.Net;
using System.Net.Http.Json;
using Application.Features.Conferences;
using Domain.Common;
using Domain.Constants;
using FluentAssertions;

namespace IntegrationTests.Features.Conferences;

[Collection(nameof(IntegrationTestCollection))]
public sealed class GetAllConferencesTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Search_Should_Be_Case_Insensitive()
    {
        // Arrange
        var organizer = await factory.CreateUserAsync(Roles.Organizer);
        var start = DateTimeOffset.UtcNow.AddDays(10);
        var conference = TestData.Conference(organizer.Id, start, start.AddDays(1));
        var token = Guid.NewGuid().ToString("N");
        conference.Name = $"Search {token}";
        await factory.ExecuteDbAsync(async db =>
        {
            db.Conferences.Add(conference);
            await db.SaveChangesAsync(Ct);
        });

        var client = factory.CreateClient();

        // Act
        var response = await client.GetAsync($"/api/conferences?Search={token.ToUpperInvariant()}", Ct);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<PagedResult<ConferenceListItemResponse>>(Ct);
        result!.Items.Should().ContainSingle(c => c.Id == conference.Id);
    }
}
