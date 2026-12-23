using System.Net;
using System.Net.Http.Json;
using Api.Requests.CheckIns;
using Domain.Constants;
using Domain.Entities;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Features.CheckIns;

[Collection(nameof(IntegrationTestCollection))]
public sealed class ConferenceCheckInTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Concurrent_CheckIns_With_The_Same_Ticket_Should_Succeed_Once()
    {
        // Arrange
        const int requestCount = 5;
        var organizer = await factory.CreateUserAsync(Roles.Organizer);
        var participant = await factory.CreateUserAsync();
        var now = DateTimeOffset.UtcNow;
        var conference = TestData.Conference(organizer.Id, now.AddHours(-1), now.AddHours(5));
        var registration = new Registration
        {
            Conference = conference,
            UserId = participant.Id,
            TicketCode = Guid.NewGuid()
        };
        await factory.ExecuteDbAsync(async db =>
        {
            db.Registrations.Add(registration);
            await db.SaveChangesAsync(Ct);
        });

        var client = factory.CreateAuthorizedClient(organizer.AccessToken);

        // Act
        var responses = await Task.WhenAll(Enumerable.Range(0, requestCount).Select(_ =>
            client.PostAsJsonAsync(
                $"/api/conferences/{conference.Id}/check-ins",
                new CheckInRequest(registration.TicketCode),
                Ct)));

        // Assert
        responses.Count(r => r.StatusCode == HttpStatusCode.OK).Should().Be(1);
        responses.Count(r => r.StatusCode == HttpStatusCode.Conflict).Should().Be(requestCount - 1);
        var checkIns = await factory.ExecuteDbAsync(db =>
            db.ConferenceCheckIns.CountAsync(c => c.RegistrationId == registration.Id, Ct));
        checkIns.Should().Be(1);
    }
}
