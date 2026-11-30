using Application.Abstractions.Data;
using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.FavouriteSessions.Delete;

public sealed class DeleteFavouriteSessionCommandHandler(IAppDbContext context, ICurrentUser currentUser)
    : ICommandHandler<DeleteFavouriteSessionCommand>
{
    public async Task<Result> Handle(DeleteFavouriteSessionCommand command, CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure(Error.Forbidden("Auth.Forbidden", "Current user could not be determined."));
        }

        var rules = await context.Conferences
            .Where(c => c.Id == command.ConferenceId && c.DeletedAt == null)
            .Select(c => new
            {
                IsUserRegistered = c.Registrations.Any(r => r.UserId == currentUser.UserId)
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (rules is null)
        {
            return Result.Failure(Error.NotFound("Conference.NotFound", $"Conference with ID '{command.ConferenceId}' was not found."));
        }

        if (!rules.IsUserRegistered)
        {
            return Result.Failure(Error.Forbidden("FavouriteSession.NotRegistered", "You must be registered for this conference to change its plan."));
        }

        var favouriteSession = await context.FavouriteSessions
            .FirstOrDefaultAsync(f => f.UserId == currentUser.UserId
                && f.SessionId == command.SessionId
                && f.Session.ConferenceId == command.ConferenceId
                && f.Session.DeletedAt == null, cancellationToken);

        if (favouriteSession is null)
        {
            return Result.Success();
        }

        context.FavouriteSessions.Remove(favouriteSession);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Success();
        }

        return Result.Success();
    }
}
