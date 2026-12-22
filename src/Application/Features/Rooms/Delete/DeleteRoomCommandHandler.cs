using Application.Abstractions.Caching;
using Application.Abstractions.Data;
using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Rooms.Delete;

public sealed class DeleteRoomCommandHandler(IAppDbContext dbContext, ICurrentUser currentUser, ICacheService cache)
    : ICommandHandler<DeleteRoomCommand>
{
    public async Task<Result> Handle(DeleteRoomCommand command, CancellationToken cancellationToken = default)
    {
        var room = await dbContext.Rooms
            .Include(r => r.Conference)
            .FirstOrDefaultAsync(r => r.Id == command.RoomId
                && r.ConferenceId == command.ConferenceId
                && r.DeletedAt == null
                && r.Conference.DeletedAt == null, cancellationToken);

        if (room is null)
        {
            return Result.Failure(Error.NotFound("Room.NotFound", $"Room with ID '{command.RoomId}' was not found."));
        }

        if (currentUser.UserId != room.Conference.OrganizerId)
        {
            return Result.Failure(Error.Forbidden("Conference.Forbidden", "Only the owner can delete rooms of this conference."));
        }

        var hasSessions = await dbContext.Sessions
            .AnyAsync(s => s.RoomId == room.Id && s.DeletedAt == null, cancellationToken);
        if (hasSessions)
        {
            return Result.Failure(
                Error.Conflict("Room.HasSessions", "The room cannot be deleted because sessions are assigned to it."));
        }

        room.DeletedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);
        await cache.RemoveByTagAsync([CacheTags.Conference(command.ConferenceId)], cancellationToken);
        return Result.Success();
    }
}
