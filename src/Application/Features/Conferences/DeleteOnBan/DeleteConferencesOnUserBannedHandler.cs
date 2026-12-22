using Application.Abstractions.Caching;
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
    ILogger<DeleteConferencesOnUserBannedHandler> logger,
    ICacheService cache) : INotificationHandler<UserBannedEvent>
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
        var tags = new List<string> { CacheTags.Conferences };
        tags.AddRange(conferences.Select(c => CacheTags.Conference(c.Id)));
        await cache.RemoveByTagAsync(tags, cancellationToken);

        logger.LogInformation(
            "Deleted {Count} active conferences of banned organizer {UserId}", conferences.Count, notification.UserId);

        foreach (var conference in conferences)
        {
            await publisher.Publish(new ConferenceCancelledEvent(conference.Id), cancellationToken);
        }
    }
}
