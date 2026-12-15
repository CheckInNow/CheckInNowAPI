using Application.Abstractions.Data;
using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.SessionRatings.Rate;

public sealed class RateSessionCommandHandler(IAppDbContext context, ICurrentUser currentUser) : ICommandHandler<RateSessionCommand, SessionRatingResponse>
{
    public async Task<Result<SessionRatingResponse>> Handle(RateSessionCommand command, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure<SessionRatingResponse>(Error.Forbidden("Auth.Forbidden", "Current user could not be determined."));
        }

        var now = DateTimeOffset.UtcNow;

        var rules = await context.Sessions
            .Where(s => s.Id == command.SessionId
                && s.ConferenceId == command.ConferenceId
                && s.DeletedAt == null
                && s.Conference.DeletedAt == null)
            .Select(s => new
            {
                RegistrationId = context.Registrations
                    .Where(r => r.UserId == currentUser.UserId && r.ConferenceId == command.ConferenceId)
                    .Select(r => (Guid?)r.Id)
                    .FirstOrDefault(),
                HasCheckIn = context.SessionCheckIns.Any(c => c.SessionId == command.SessionId
                    && c.Registration.UserId == currentUser.UserId),
                IsSessionEnded = s.EndTime <= now
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (rules is null)
        {
            return Result.Failure<SessionRatingResponse>(Error.NotFound("Session.NotFound", $"Session with ID '{command.SessionId}' was not found."));
        }

        if (rules.RegistrationId is null || !rules.HasCheckIn)
        {
            return Result.Failure<SessionRatingResponse>(Error.Forbidden("SessionRating.NotAttended", "You can rate only sessions you attended."));
        }

        if (!rules.IsSessionEnded)
        {
            return Result.Failure<SessionRatingResponse>(Error.Conflict("SessionRating.SessionNotEnded", "You can rate a session only after it has ended."));
        }

        var rating = await context.SessionRatings
            .FirstOrDefaultAsync(r => r.SessionId == command.SessionId
                && r.RegistrationId == rules.RegistrationId, cancellationToken);

        if (rating is null)
        {
            rating = new SessionRating
            {
                RegistrationId = rules.RegistrationId.Value,
                SessionId = command.SessionId
            };
            context.SessionRatings.Add(rating);
        }

        rating.Value = command.Value;

        await context.SaveChangesAsync(cancellationToken);

        return Result.Success(new SessionRatingResponse(rating.SessionId, rating.Value, rating.LastModifiedAt ?? rating.CreatedAt));
    }
}
