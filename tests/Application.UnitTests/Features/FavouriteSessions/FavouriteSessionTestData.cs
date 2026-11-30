using Application.UnitTests.Features.Registrations;
using Application.UnitTests.Features.Sessions;
using Domain.Entities;
using Infrastructure.Persistence;

namespace Application.UnitTests.Features.FavouriteSessions;

internal static class FavouriteSessionTestData
{
    public sealed record Scenario(Conference Conference, Session Session, ApplicationUser User);

    public static async Task<Scenario> SeedRegisteredUserWithSessionAsync(AppDbContext dbContext)
    {
        var conference = await RegistrationTestData.SeedConferenceAsync(dbContext);
        var session = await SeedSessionAsync(dbContext, conference, conference.StartDate.AddHours(1), conference.StartDate.AddHours(2));
        var user = await RegistrationTestData.SeedUserAsync(dbContext);
        await RegistrationTestData.SeedRegistrationAsync(dbContext, conference.Id, user.Id);

        return new Scenario(conference, session, user);
    }

    public static async Task<Session> SeedSessionAsync(
        AppDbContext dbContext,
        Conference conference,
        DateTimeOffset start,
        DateTimeOffset end,
        string title = "Session")
    {
        var room = await SessionTestData.SeedRoomAsync(dbContext, conference.Id, $"Room {Guid.NewGuid():N}");
        var speaker = await SessionTestData.SeedSpeakerAsync(dbContext, conference.Id);

        return await SessionTestData.SeedSessionAsync(dbContext, conference, room, speaker, start, end, title);
    }

    public static async Task<FavouriteSession> SeedFavouriteAsync(AppDbContext dbContext, Guid userId, Guid sessionId)
    {
        var favourite = new FavouriteSession { UserId = userId, SessionId = sessionId };
        dbContext.FavouriteSessions.Add(favourite);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        return favourite;
    }
}
