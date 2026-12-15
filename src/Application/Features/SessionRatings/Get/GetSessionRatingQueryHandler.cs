using Application.Abstractions.Data;
using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Application.Features.SessionRatings.Rate;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.SessionRatings.Get;

public sealed class GetSessionRatingQueryHandler(IAppDbContext context, ICurrentUser currentUser) : IQueryHandler<GetSessionRatingQuery, SessionRatingResponse>
{
    public async Task<Result<SessionRatingResponse>> Handle(GetSessionRatingQuery query, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure<SessionRatingResponse>(Error.Forbidden("Auth.Forbidden", "Current user could not be determined."));
        }

        var rating = await context.SessionRatings
            .Where(r => r.SessionId == query.SessionId
                && r.Session.ConferenceId == query.ConferenceId
                && r.Session.DeletedAt == null
                && r.Session.Conference.DeletedAt == null
                && r.Registration.UserId == currentUser.UserId)
            .Select(r => new SessionRatingResponse(r.SessionId, r.Value, r.LastModifiedAt ?? r.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);

        if (rating is null)
        {
            return Result.Failure<SessionRatingResponse>(Error.NotFound("SessionRating.NotFound", "You have not rated this session yet."));
        }

        return Result.Success(rating);
    }
}
