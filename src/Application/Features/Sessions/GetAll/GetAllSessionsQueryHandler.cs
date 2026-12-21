using Application.Abstractions.Caching;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Sessions.GetAll;

public sealed class GetAllSessionsQueryHandler(IAppDbContext dbContext, ICacheService cache)
    : IQueryHandler<GetAllSessionsQuery, PagedResult<SessionListItemResponse>>
{
    public async Task<Result<PagedResult<SessionListItemResponse>>> Handle(GetAllSessionsQuery query, CancellationToken cancellationToken = default)
    {
        var sessions = await cache.GetOrCreateAsync(
            $"conference:{query.ConferenceId}:sessions:{query.Page}:{query.PageSize}",
            ct => LoadAsync(query, ct),
            [CacheTags.Conference(query.ConferenceId)],
            expiration: null,
            cancellationToken);

        if (sessions is null)
        {
            return Result.Failure<PagedResult<SessionListItemResponse>>(
                Error.NotFound("Conference.NotFound", $"Conference with ID '{query.ConferenceId}' was not found."));
        }

        return Result.Success(sessions);
    }

    private async Task<PagedResult<SessionListItemResponse>?> LoadAsync(GetAllSessionsQuery query, CancellationToken cancellationToken)
    {
        var conferenceExists = await dbContext.Conferences
            .AnyAsync(c => c.Id == query.ConferenceId && c.DeletedAt == null, cancellationToken);
        if (!conferenceExists)
        {
            return null;
        }

        var sessions = dbContext.Sessions
            .Where(s => s.ConferenceId == query.ConferenceId && s.DeletedAt == null);

        var totalCount = await sessions.CountAsync(cancellationToken);

        var items = await sessions
            .OrderBy(s => s.StartTime)
            .ThenBy(s => s.Room.Name)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(s => new SessionListItemResponse(
                s.Id,
                s.Title,
                s.StartTime,
                s.EndTime,
                s.RoomId,
                s.Room.Name,
                s.SpeakerId,
                s.Speaker.FirstName + " " + s.Speaker.LastName))
            .ToListAsync(cancellationToken);

        return new PagedResult<SessionListItemResponse>(items, totalCount, query.Page, query.PageSize);
    }
}
