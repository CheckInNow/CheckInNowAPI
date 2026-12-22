using Application.Abstractions.Caching;
using Application.Abstractions.Data;
using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Speakers.Update;

public sealed class UpdateSpeakerCommandHandler(IAppDbContext dbContext, ICurrentUser currentUser, ICacheService cache)
    : ICommandHandler<UpdateSpeakerCommand>
{
    public async Task<Result> Handle(UpdateSpeakerCommand command, CancellationToken cancellationToken = default)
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
            return Result.Failure(Error.Forbidden("Conference.Forbidden", "Only the owner can edit speakers of this conference."));
        }

        if (command.FirstName is not null)
        {
            speaker.FirstName = command.FirstName;
        }

        if (command.LastName is not null)
        {
            speaker.LastName = command.LastName;
        }

        if (command.Bio is not null)
        {
            speaker.Bio = command.Bio;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await cache.RemoveByTagAsync([CacheTags.Conference(command.ConferenceId)], cancellationToken);
        return Result.Success();
    }
}
