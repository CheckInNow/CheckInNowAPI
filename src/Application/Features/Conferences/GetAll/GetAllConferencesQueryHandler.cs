using Application.Abstractions.Caching;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Conferences.GetAll;

public sealed class GetAllConferencesQueryHandler(IAppDbContext dbContext, ICacheService cache)
    : IQueryHandler<GetAllConferencesQuery, PagedResult<ConferenceListItemResponse>>
{
    public async Task<Result<PagedResult<ConferenceListItemResponse>>> Handle(GetAllConferencesQuery query, CancellationToken cancellationToken = default)
    {
        var search = query.Search?.Trim().ToLowerInvariant();
        var key = $"conferences:list:{query.Page}:{query.PageSize}:{query.Status}:{search}";

        var pagedResult = await cache.GetOrCreateAsync(
            key,
            ct => LoadAsync(query, ct),
            [CacheTags.Conferences],
            expiration: null,
            cancellationToken);

        return Result.Success(pagedResult);
    }

    private async Task<PagedResult<ConferenceListItemResponse>> LoadAsync(GetAllConferencesQuery query, CancellationToken cancellationToken)
    {
        var conferences = dbContext.Conferences
            .Where(c => c.DeletedAt == null);

        if (query.Status is { } status)
        {
            conferences = conferences.WhereStatus(status, DateTimeOffset.UtcNow);
        }

        conferences = conferences.WhereSearch(query.Search);

        var totalCount = await conferences.CountAsync(cancellationToken);

        var ordered = query.Status is { } orderStatus
            ? conferences.OrderByStatus(orderStatus)
            : conferences.OrderByDescending(c => c.CreatedAt);

        var items = await ordered
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(c => new ConferenceListItemResponse(c.Id, c.Name, c.StartDate,
                c.EndDate, c.Location, c.ParticipantLimit))
            .ToListAsync(cancellationToken);

        return new PagedResult<ConferenceListItemResponse>(items, totalCount, query.Page, query.PageSize);
    }
}
