using Application.Abstractions.Data;
using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Conferences.GetStaffed;

public sealed class GetStaffedConferencesQueryHandler(IAppDbContext dbContext, ICurrentUser currentUser)
    : IQueryHandler<GetStaffedConferencesQuery, PagedResult<ConferenceListItemResponse>>
{
    public async Task<Result<PagedResult<ConferenceListItemResponse>>> Handle(
        GetStaffedConferencesQuery query,
        CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure<PagedResult<ConferenceListItemResponse>>(
                Error.Forbidden("Auth.Forbidden", "Current user could not be determined."));
        }

        var userId = currentUser.UserId.Value;
        var conferences = dbContext.Conferences
            .Where(c => c.DeletedAt == null && c.DoorStaff.Any(d => d.UserId == userId));

        if (query.Status is { } status)
        {
            conferences = conferences.WhereStatus(status, DateTimeOffset.UtcNow);
        }

        conferences = conferences.WhereSearch(query.Search);

        var totalCount = await conferences.CountAsync(cancellationToken);

        var ordered = query.Status is { } orderStatus
            ? conferences.OrderByStatus(orderStatus)
            : conferences.OrderBy(c => c.StartDate).ThenBy(c => c.Id);

        var items = await ordered
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(c => new ConferenceListItemResponse(c.Id, c.Name, c.StartDate,
                c.EndDate, c.Location, c.ParticipantLimit))
            .ToListAsync(cancellationToken);

        return Result.Success(new PagedResult<ConferenceListItemResponse>(items, totalCount, query.Page, query.PageSize));
    }
}
