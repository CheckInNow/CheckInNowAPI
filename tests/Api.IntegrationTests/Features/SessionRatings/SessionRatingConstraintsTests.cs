using Domain.Constants;
using Domain.Entities;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Features.SessionRatings;

[Collection(nameof(IntegrationTestCollection))]
public sealed class SessionRatingConstraintsTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task SessionRating_Should_Reject_Value_Outside_Range(int value)
    {
        // Arrange
        var organizer = await factory.CreateUserAsync(Roles.Organizer);
        var participant = await factory.CreateUserAsync();
        var start = DateTimeOffset.UtcNow.AddDays(-2);
        var conference = TestData.Conference(organizer.Id, start, start.AddDays(1));
        var room = TestData.Room(conference.Id);
        var speaker = TestData.Speaker(conference.Id);
        var session = TestData.Session(conference.Id, room.Id, speaker.Id, start.AddHours(1), start.AddHours(2));
        var registration = new Registration { ConferenceId = conference.Id, UserId = participant.Id, TicketCode = Guid.NewGuid() };
        await factory.ExecuteDbAsync(async db =>
        {
            db.AddRange(conference, room, speaker, session, registration);
            await db.SaveChangesAsync(Ct);
        });

        // Act
        var act = () => factory.ExecuteDbAsync(async db =>
        {
            db.SessionRatings.Add(new SessionRating { RegistrationId = registration.Id, SessionId = session.Id, Value = value });
            await db.SaveChangesAsync(Ct);
        });

        // Assert
        await act.Should().ThrowAsync<DbUpdateException>();
    }
}
