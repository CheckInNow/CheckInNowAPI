using Application.Abstractions.Data;
using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.FavouriteSessions.Add;

public sealed class AddFavouriteSessionCommandHandler(IAppDbContext context, ICurrentUser currentUser) : ICommandHandler<AddFavouriteSessionCommand, AddFavouriteSessionResponse>
{
    public async Task<Result<AddFavouriteSessionResponse>> Handle(AddFavouriteSessionCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure<AddFavouriteSessionResponse>(Error.Forbidden("Auth.Forbidden", "Current user could not be determined."));
        }

        var rules = await context.Sessions.Where(s => s.Id == command.SessionId
            && s.DeletedAt == null
            && s.ConferenceId == command.ConferenceId
            && s.Conference.DeletedAt == null)
            .Select(s => new
            {
                SessionStartTime = s.StartTime,
                SessionEndTime = s.EndTime,
                IsUserRegistered = context.Registrations.Any(r => r.UserId == currentUser.UserId
                    && r.ConferenceId == command.ConferenceId),
                IsSessionAlreadyEnded = s.EndTime <= DateTimeOffset.UtcNow,
                IsAlreadyFavourite = context.FavouriteSessions.Any(f => f.UserId == currentUser.UserId
                    && f.SessionId == command.SessionId)
            }).SingleOrDefaultAsync(cancellationToken);

        if (rules is null)
        {
            return Result.Failure<AddFavouriteSessionResponse>(Error.NotFound("Session.NotFound", $"Session with ID '{command.SessionId}' was not found."));
        }

        if (!rules.IsUserRegistered)
        {
            return Result.Failure<AddFavouriteSessionResponse>(Error.Forbidden("FavouriteSession.NotRegistered", "You must be registered for this conference to add its sessions to your plan."));
        }

        if (rules.IsSessionAlreadyEnded && !rules.IsAlreadyFavourite)
        {
            return Result.Failure<AddFavouriteSessionResponse>(Error.Conflict("Session.AlreadyEnded", "Session has already ended and cannot be added to your plan."));
        }

        var overlappingSessions = await context.FavouriteSessions
            .Where(fs => fs.Session.StartTime < rules.SessionEndTime
                && rules.SessionStartTime < fs.Session.EndTime
                && fs.UserId == currentUser.UserId
                && fs.Session.ConferenceId == command.ConferenceId
                && fs.Session.DeletedAt == null
                && fs.SessionId != command.SessionId)
            .Select(fs => new ConflictingSession(
                fs.SessionId,
                fs.Session.Title,
                fs.Session.StartTime,
                fs.Session.EndTime))
            .ToListAsync(cancellationToken);

        var overlappingSessionsResponse = new AddFavouriteSessionResponse(overlappingSessions);

        if (rules.IsAlreadyFavourite)
        {
            return Result.Success(overlappingSessionsResponse);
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
            var addedConcurrently = await context.FavouriteSessions
                .AnyAsync(f => f.SessionId == command.SessionId && f.UserId == currentUser.UserId, cancellationToken);

            if (!addedConcurrently)
            {
                throw;
            }

            return Result.Success(overlappingSessionsResponse);
        }

        return Result.Success(overlappingSessionsResponse);
    }
}
