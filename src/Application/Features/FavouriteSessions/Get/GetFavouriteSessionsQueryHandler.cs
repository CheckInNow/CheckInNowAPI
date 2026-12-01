using Application.Abstractions.Data;
using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.FavouriteSessions.Get;

public sealed class GetFavouriteSessionsQueryHandler(IAppDbContext context, ICurrentUser currentUser) : IQueryHandler<GetFavouriteSessionsQuery, PagedResult<GetFavouriteSessionsListItem>>
{
    public async Task<Result<PagedResult<GetFavouriteSessionsListItem>>> Handle(GetFavouriteSessionsQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure<PagedResult<GetFavouriteSessionsListItem>>(
                Error.Forbidden("Auth.Forbidden", "Current user could not be determined."));
        }

        var rules = await context.Conferences
            .Where(c => c.Id == request.ConferenceId && c.DeletedAt == null)
            .Select(c => new
            {
                IsUserRegistered = c.Registrations.Any(r => r.UserId == currentUser.UserId)
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (rules is null)
        {
            return Result.Failure<PagedResult<GetFavouriteSessionsListItem>>(
                Error.NotFound("Conference.NotFound", $"Conference with ID '{request.ConferenceId}' was not found."));
        }

        if (!rules.IsUserRegistered)
        {
            return Result.Failure<PagedResult<GetFavouriteSessionsListItem>>(
                Error.Forbidden("FavouriteSession.NotRegistered", "You must be registered for this conference to get its plan."));
        }

        var page = Math.Clamp(request.Page, 1, 100);
        var pageSize = Math.Clamp(request.PageSize, 1, 25);

        var responseQuery = context.FavouriteSessions
            .Where(f => f.UserId == currentUser.UserId
                && f.Session.ConferenceId == request.ConferenceId
                && f.Session.DeletedAt == null);

        var totalCount = await responseQuery.CountAsync(cancellationToken);

        var items = await responseQuery
            .OrderBy(f => f.Session.StartTime)
            .ThenBy(f => f.SessionId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(f => new GetFavouriteSessionsListItem(
                f.SessionId,
                f.Session.Title,
                f.Session.StartTime,
                f.Session.EndTime,
                f.Session.RoomId,
                f.Session.Room.Name,
                f.Session.SpeakerId,
                f.Session.Speaker.FirstName + " " + f.Session.Speaker.LastName,
                context.FavouriteSessions
                    .Where(fs => fs.Session.StartTime < f.Session.EndTime
                        && f.Session.StartTime < fs.Session.EndTime
                        && fs.UserId == currentUser.UserId
                        && fs.Session.ConferenceId == request.ConferenceId
                        && fs.Session.DeletedAt == null
                        && fs.SessionId != f.SessionId)
                    .OrderBy(fs => fs.Session.StartTime)
                    .ThenBy(fs => fs.SessionId)
                    .Select(fs => new ConflictingSession(
                        fs.SessionId,
                        fs.Session.Title,
                        fs.Session.StartTime,
                        fs.Session.EndTime))
                    .ToList()))
            .ToListAsync(cancellationToken);

        var pagedResult = new PagedResult<GetFavouriteSessionsListItem>(items, totalCount, page, pageSize);

        return Result.Success(pagedResult);
    }
}
