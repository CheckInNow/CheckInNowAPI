using Application.Abstractions.Caching;
using Application.Abstractions.Data;
using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Speakers.Delete;

public sealed class DeleteSpeakerCommandHandler(IAppDbContext dbContext, ICurrentUser currentUser, ICacheService cache)
    : ICommandHandler<DeleteSpeakerCommand>
{
    public async Task<Result> Handle(DeleteSpeakerCommand command, CancellationToken cancellationToken = default)
    {
        var speaker = await dbContext.Speakers
            .Include(s => s.Conference)
            .FirstOrDefaultAsync(s => s.Id == command.SpeakerId
                && s.ConferenceId == command.ConferenceId
                && s.DeletedAt == null
                && s.Conference.DeletedAt == null, cancellationToken);

        if (speaker is null)
        {
            return Result.Failure(Error.NotFound("Speaker.NotFound", $"Speaker with ID '{command.SpeakerId}' was not found."));
        }

        if (currentUser.UserId != speaker.Conference.OrganizerId)
        {
            return Result.Failure(Error.Forbidden("Conference.Forbidden", "Only the owner can delete speakers of this conference."));
        }

        var hasSessions = await dbContext.Sessions
            .AnyAsync(s => s.SpeakerId == speaker.Id && s.DeletedAt == null, cancellationToken);
        if (hasSessions)
        {
            return Result.Failure(
                Error.Conflict("Speaker.HasSessions", "The speaker cannot be deleted because sessions are assigned to them."));
        }

        speaker.DeletedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        await cache.RemoveByTagAsync([CacheTags.Conference(command.ConferenceId)], cancellationToken);
        return Result.Success();
    }
}
