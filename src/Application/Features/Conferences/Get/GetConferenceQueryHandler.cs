using Application.Abstractions.Caching;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Conferences.Get;

public sealed class GetConferenceQueryHandler(IAppDbContext dbContext, ICacheService cache) : IQueryHandler<GetConferenceQuery, ConferenceDetailResponse>
{
    public async Task<Result<ConferenceDetailResponse>> Handle(GetConferenceQuery request, CancellationToken cancellationToken)
    {
        var response = await cache.GetOrCreateAsync(
            $"conference:{request.Id}:details",
            ct => LoadAsync(request.Id, ct),
            [CacheTags.Conference(request.Id)],
            expiration: null,
            cancellationToken);

        if (response is null)
        {
            return Result.Failure<ConferenceDetailResponse>(Error.NotFound("Conference.NotFound", $"Conference with ID '{request.Id}' was not found."));
        }

        return Result.Success(response);
    }

    private async Task<ConferenceDetailResponse?> LoadAsync(Guid conferenceId, CancellationToken cancellationToken)
    {
        return await dbContext.Conferences
            .Where(c => c.Id == conferenceId && c.DeletedAt == null)
            .Select(c => new ConferenceDetailResponse(c.Id, c.Name, c.Description, c.StartDate, c.EndDate, c.Location, c.ParticipantLimit))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
