using Application.Abstractions.Caching;
using Application.Abstractions.Data;
using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using MediatR;

namespace Application.Features.Conferences.Delete;

public sealed class DeleteConferenceCommandHandler(IAppDbContext dbContext, ICurrentUser currentUser, IPublisher publisher, ICacheService cache)
    : ICommandHandler<DeleteConferenceCommand>
{
    public async Task<Result> Handle(DeleteConferenceCommand command, CancellationToken cancellationToken = default)
    {
        var conference = await dbContext.Conferences.FindAsync([command.Id], cancellationToken);
        if (conference is null || conference.DeletedAt is not null)
        {
            return Result.Failure(Error.NotFound("Conference.NotFound", $"Conference with ID '{command.Id}' was not found."));
        }

        if (currentUser.UserId != conference.OrganizerId)
        {
            return Result.Failure(Error.Forbidden("Conference.Forbidden", "Only the owner can delete this conference."));
        }

        var now = DateTimeOffset.UtcNow;

        // Soft delete
        conference.DeletedAt = now;

        await dbContext.SaveChangesAsync(cancellationToken);
        await cache.RemoveByTagAsync([CacheTags.Conferences, CacheTags.Conference(command.Id)], cancellationToken);

        if (conference.EndDate > now)
        {
            await publisher.Publish(new ConferenceCancelledEvent(conference.Id), cancellationToken);
        }

        return Result.Success();
    }
}
