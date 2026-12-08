using Application.Abstractions.Data;
using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.DoorStaff.Add;

public sealed class AddConferenceDoorStaffCommandHandler(
    IAppDbContext dbContext,
    ICurrentUser currentUser,
    UserManager<ApplicationUser> userManager) : ICommandHandler<AddConferenceDoorStaffCommand>
{
    public async Task<Result> Handle(AddConferenceDoorStaffCommand command, CancellationToken cancellationToken)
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
                Error.Forbidden("Conference.Forbidden", "Only the owner can add door staff to this conference."));
        }

        var user = await userManager.FindByEmailAsync(command.Email);

        if (user is null || !user.EmailConfirmed)
        {
            return Result.Failure(
                Error.NotFound("User.NotFound", $"User with email {command.Email} not found or has not confirmed it."));
        }

        if (user.Id == currentUser.UserId)
        {
            return Result.Failure(
                Error.Conflict("DoorStaff.CannotAddOwner", $"You cannot add yourself as door staff."));
        }

        var isAlreadyDoorStaff = await dbContext.ConferenceDoorStaff
            .AnyAsync(d => d.ConferenceId == conference.Id && d.UserId == user.Id, cancellationToken);

        if (isAlreadyDoorStaff)
        {
            return Result.Failure(
                Error.Conflict("DoorStaff.AlreadyAdded", $"User with email {command.Email} is already door staff in this conference."));
        }

        var conferenceDoorStaff = new ConferenceDoorStaff
        {
            ConferenceId = conference.Id,
            UserId = user.Id,
        };

        dbContext.ConferenceDoorStaff.Add(conferenceDoorStaff);
        await dbContext.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
