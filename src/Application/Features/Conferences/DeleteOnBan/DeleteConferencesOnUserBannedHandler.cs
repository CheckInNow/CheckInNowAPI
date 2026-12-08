using Application.Abstractions.Data;
using Application.Features.Conferences.Delete;
using Application.Features.Users.Ban;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Application.Features.Conferences.DeleteOnBan;

public sealed class DeleteConferencesOnUserBannedHandler(
    IAppDbContext dbContext,
    IPublisher publisher,
    ILogger<DeleteConferencesOnUserBannedHandler> logger) : INotificationHandler<UserBannedEvent>
{
    public async Task Handle(UserBannedEvent notification, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;

        var conferences = await dbContext.Conferences
            .Where(c => c.OrganizerId == notification.UserId
                && c.DeletedAt == null
                && c.EndDate > now)
            .ToListAsync(cancellationToken);

        if (conferences.Count == 0)
        {
            return;
        }

        foreach (var conference in conferences)
        {
            conference.DeletedAt = now;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Deleted {Count} active conferences of banned organizer {UserId}", conferences.Count, notification.UserId);

        foreach (var conference in conferences)
        {
            await publisher.Publish(new ConferenceCancelledEvent(conference.Id), cancellationToken);
        }
    }
}
