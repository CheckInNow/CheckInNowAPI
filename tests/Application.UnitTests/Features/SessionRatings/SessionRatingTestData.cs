using Application.UnitTests.Features.FavouriteSessions;
using Application.UnitTests.Features.Registrations;
using Domain.Entities;
using Infrastructure.Persistence;

namespace Application.UnitTests.Features.SessionRatings;

internal static class SessionRatingTestData
{
    public sealed record Scenario(Conference Conference, Session Session, ApplicationUser User, Registration Registration);

    public static async Task<Scenario> SeedAttendedEndedSessionAsync(AppDbContext dbContext, bool withCheckIn = true)
    {
        var conference = await RegistrationTestData.SeedConferenceAsync(dbContext);
        var session = await FavouriteSessionTestData.SeedSessionAsync(dbContext, conference, DateTimeOffset.UtcNow.AddHours(-3), DateTimeOffset.UtcNow.AddHours(-2));
        var user = await RegistrationTestData.SeedUserAsync(dbContext);
        var registration = await RegistrationTestData.SeedRegistrationAsync(dbContext, conference.Id, user.Id);

        if (withCheckIn)
        {
            await SeedCheckInAsync(dbContext, registration.Id, session.Id);
        }

        return new Scenario(conference, session, user, registration);
    }

    public static async Task<Registration> SeedOtherAttendeeAsync(AppDbContext dbContext, Scenario scenario)
    {
        var user = await RegistrationTestData.SeedUserAsync(dbContext, firstName: "Jan", lastName: "Nowak");
        var registration = await RegistrationTestData.SeedRegistrationAsync(dbContext, scenario.Conference.Id, user.Id);
        await SeedCheckInAsync(dbContext, registration.Id, scenario.Session.Id);
        return registration;
    }

    public static async Task SeedCheckInAsync(AppDbContext dbContext, Guid registrationId, Guid sessionId)
    {
        dbContext.SessionCheckIns.Add(new SessionCheckIn
        {
            RegistrationId = registrationId,
            SessionId = sessionId,
            CheckedInAt = DateTimeOffset.UtcNow.AddHours(-3)
        });
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public static async Task<SessionRating> SeedRatingAsync(AppDbContext dbContext, Guid registrationId, Guid sessionId, int value)
    {
        var rating = new SessionRating { RegistrationId = registrationId, SessionId = sessionId, Value = value };
        dbContext.SessionRatings.Add(rating);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
        return rating;
    }
}
