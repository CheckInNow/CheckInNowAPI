using Application.Abstractions.Caching;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Application.Features.Conferences.Delete;
using Application.Features.Users.Ban;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Application.Features.Conferences.DeleteOnBan;

public sealed class DeleteConferencesOnUserBannedHandler(
    IAppDbContext dbContext,
    IDomainEventQueue domainEventQueue,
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
            domainEventQueue.Add(new ConferenceCancelledEvent(conference.Id));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        var tagsToRemove = new List<string> { CacheTags.Conferences };
        tagsToRemove.AddRange(conferences.Select(c => CacheTags.Conference(c.Id)));
        await cache.RemoveByTagAsync(tagsToRemove, cancellationToken);

        logger.LogInformation(
            "Deleted {Count} active conferences of banned organizer {UserId}", conferences.Count, notification.UserId);
    }
}
