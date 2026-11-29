using Application.Abstractions.Data;
using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.FavouriteSessions.Add;

public sealed class AddFavouriteSessionCommandHandler(IAppDbContext context, ICurrentUser currentUser) : ICommandHandler<AddFavouriteSessionCommand>
{
    public async Task<Result> Handle(AddFavouriteSessionCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure(Error.Forbidden("Auth.Forbidden", "Current user could not be determined."));
        }

        var rules = await context.Sessions.Where(s => s.Id == command.SessionId
            && s.DeletedAt == null
            && s.ConferenceId == command.ConferenceId
            && s.Conference.DeletedAt == null)
            .Select(s => new
            {
                IsUserRegistered = context.Registrations.Any(r => r.UserId == currentUser.UserId
                    && r.ConferenceId == command.ConferenceId),
                IsSessionAlreadyEnded = s.EndTime <= DateTimeOffset.UtcNow,
                IsAlreadyFavourite = context.FavouriteSessions.Any(f => f.UserId == currentUser.UserId
                    && f.SessionId == command.SessionId)
            }).SingleOrDefaultAsync(cancellationToken);

        if (rules is null)
        {
            return Result.Failure(Error.NotFound("Session.NotFound", $"Session with ID '{command.SessionId}' was not found."));
        }

        if (!rules.IsUserRegistered)
        {
            return Result.Failure(Error.Forbidden("FavouriteSession.NotRegistered", "You must be registered for this conference to add its sessions to your plan."));
        }

        if (rules.IsAlreadyFavourite)
        {
            return Result.Success();
        }

        if (rules.IsSessionAlreadyEnded)
        {
            return Result.Failure(Error.Conflict("Session.AlreadyEnded", "Session has already ended and cannot be added to your plan."));
        }

        var favouriteSession = new FavouriteSession
        {
            UserId = currentUser.UserId.Value,
            SessionId = command.SessionId,
        };

        context.FavouriteSessions.Add(favouriteSession);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            var scannedConcurrently = await context.FavouriteSessions
                .AnyAsync(f => f.SessionId == command.SessionId && f.UserId == currentUser.UserId, cancellationToken);

            if (!scannedConcurrently)
            {
                throw;
            }

            return Result.Success();
        }

        return Result.Success();
    }
}
