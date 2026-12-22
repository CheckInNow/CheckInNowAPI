using Application.Abstractions.Caching;
using Application.Abstractions.Data;
using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Rooms.Update;

public sealed class UpdateRoomCommandHandler(IAppDbContext dbContext, ICurrentUser currentUser, ICacheService cache)
    : ICommandHandler<UpdateRoomCommand>
{
    public async Task<Result> Handle(UpdateRoomCommand command, CancellationToken cancellationToken = default)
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
            return Result.Failure(Error.Forbidden("Conference.Forbidden", "Only the owner can edit rooms of this conference."));
        }

        if (command.Name is not null && command.Name != room.Name)
        {
            var nameTaken = await dbContext.Rooms
                .AnyAsync(r => r.ConferenceId == room.ConferenceId
                    && r.Id != room.Id
                    && r.DeletedAt == null
                    && r.Name == command.Name, cancellationToken);
            if (nameTaken)
            {
                return Result.Failure(
                    Error.Conflict("Room.NameTaken", $"A room named '{command.Name}' already exists in this conference."));
            }

            room.Name = command.Name;
        }

        if (command.Capacity is not null)
        {
            room.Capacity = command.Capacity;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await cache.RemoveByTagAsync([CacheTags.Conference(command.ConferenceId)], cancellationToken);
        return Result.Success();
    }
}
