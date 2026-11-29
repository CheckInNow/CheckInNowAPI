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
            .Select(r => new GetFavouriteSessionsListItem(
                r.SessionId,
                r.Session.Title,
                r.Session.StartTime,
                r.Session.EndTime,
                r.Session.RoomId,
                r.Session.Room.Name,
                r.Session.SpeakerId,
                r.Session.Speaker.FirstName + " " + r.Session.Speaker.LastName
                ))
            .ToListAsync(cancellationToken);

        var pagedResult = new PagedResult<GetFavouriteSessionsListItem>(items, totalCount, page, pageSize);

        return Result.Success(pagedResult);
    }
}
