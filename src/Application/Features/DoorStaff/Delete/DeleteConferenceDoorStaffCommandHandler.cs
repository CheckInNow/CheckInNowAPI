using Application.Abstractions.Data;
using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.DoorStaff.Delete;

public sealed class DeleteConferenceDoorStaffCommandHandler(IAppDbContext dbContext, ICurrentUser currentUser)
    : ICommandHandler<DeleteConferenceDoorStaffCommand>
{
    public async Task<Result> Handle(DeleteConferenceDoorStaffCommand command, CancellationToken cancellationToken)
    {
        var conference = await dbContext.Conferences.FindAsync([command.ConferenceId], cancellationToken);
        if (conference is null || conference.DeletedAt is not null)
        {
            return Result.Failure(
                Error.NotFound("Conference.NotFound", $"Conference with ID '{command.ConferenceId}' was not found."));
        }

        if (currentUser.UserId != conference.OrganizerId)
        {
            return Result.Failure(
                Error.Forbidden("Conference.Forbidden", "Only the owner can delete door staff to this conference."));
        }

        var doorStaff = await dbContext.ConferenceDoorStaff
            .FirstOrDefaultAsync(cd => cd.ConferenceId == command.ConferenceId && cd.UserId == command.UserId, cancellationToken);

        if (doorStaff is null)
        {
            return Result.Failure(
                Error.NotFound("DoorStaff.NotFound", $"User with ID '{command.UserId}' is not door staff of this conference."));
        }

        dbContext.ConferenceDoorStaff.Remove(doorStaff);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
