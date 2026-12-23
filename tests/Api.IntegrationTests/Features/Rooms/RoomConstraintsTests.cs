using Domain.Constants;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace IntegrationTests.Features.Rooms;

[Collection(nameof(IntegrationTestCollection))]
public sealed class RoomConstraintsTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Room_Name_Should_Be_Unique_Within_Conference()
    {
        // Arrange
        var organizer = await factory.CreateUserAsync(Roles.Organizer);
        var start = DateTimeOffset.UtcNow.AddDays(10);
        var conference = TestData.Conference(organizer.Id, start, start.AddDays(1));
        await factory.ExecuteDbAsync(async db =>
        {
            db.Conferences.Add(conference);
            db.Rooms.Add(TestData.Room(conference.Id, "Main Hall"));
            await db.SaveChangesAsync(Ct);
        });

        // Act
        var act = () => factory.ExecuteDbAsync(async db =>
        {
            db.Rooms.Add(TestData.Room(conference.Id, "Main Hall"));
            await db.SaveChangesAsync(Ct);
        });

        // Assert
        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Room_Name_Of_Deleted_Room_Should_Be_Reusable()
    {
        // Arrange
        var organizer = await factory.CreateUserAsync(Roles.Organizer);
        var start = DateTimeOffset.UtcNow.AddDays(10);
        var conference = TestData.Conference(organizer.Id, start, start.AddDays(1));
        var deletedRoom = TestData.Room(conference.Id, "Workshop Room");
        deletedRoom.DeletedAt = DateTimeOffset.UtcNow;
        await factory.ExecuteDbAsync(async db =>
        {
            db.Conferences.Add(conference);
            db.Rooms.Add(deletedRoom);
            await db.SaveChangesAsync(Ct);
        });

        // Act
        var act = () => factory.ExecuteDbAsync(async db =>
        {
            db.Rooms.Add(TestData.Room(conference.Id, "Workshop Room"));
            await db.SaveChangesAsync(Ct);
        });

        // Assert
        await act.Should().NotThrowAsync();
    }
}
