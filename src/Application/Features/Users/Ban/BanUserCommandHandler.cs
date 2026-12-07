using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Application.Features.Users.Ban;

public sealed class BanUserCommandHandler(
    UserManager<ApplicationUser> userManager,
    ICurrentUser currentUser,
    IPublisher publisher)
    : ICommandHandler<BanUserCommand>
{
    public async Task<Result> Handle(BanUserCommand command, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(command.UserId.ToString());
        if (user is null)
        {
            return Result.Failure(Error.NotFound("User.NotFound", $"User with ID '{command.UserId}' was not found."));
        }

        if (user.Id == currentUser.UserId)
        {
            return Result.Failure(Error.Forbidden("User.CannotModifySelf", "Administrators cannot ban themselves or change their own roles."));
        }

        // 
        if (user.LockoutEnd == DateTimeOffset.MaxValue)
        {
            return Result.Failure(Error.Conflict("User.AlreadyBanned", "The user is already banned."));
        }

        
        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.MaxValue;
        user.AccessFailedCount = 0;

        
        user.RefreshToken = null;
        user.RefreshTokenExpiryTime = null;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            return Result.Failure(Error.Failure("User.UpdateFailed", string.Join(" ", result.Errors.Select(e => e.Description))));
        }

        await publisher.Publish(new UserBannedEvent(user.Id), cancellationToken);
        return Result.Success();
    }
}
