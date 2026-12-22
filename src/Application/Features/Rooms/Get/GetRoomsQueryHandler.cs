using Application.Abstractions.Caching;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Rooms.Get;

public sealed class GetRoomsQueryHandler(IAppDbContext dbContext, ICacheService cache) : IQueryHandler<GetRoomsQuery, List<RoomResponse>>
{
    public async Task<Result<List<RoomResponse>>> Handle(GetRoomsQuery query, CancellationToken cancellationToken = default)
    {
        var rooms = await cache.GetOrCreateAsync(
            $"conference:{query.ConferenceId}:rooms",
            ct => LoadAsync(query.ConferenceId, ct),
            [CacheTags.Conference(query.ConferenceId)],
            expiration: null,
            cancellationToken);

        if (rooms is null)
        {
            return Result.Failure<List<RoomResponse>>(
                Error.NotFound("Conference.NotFound", $"Conference with ID '{query.ConferenceId}' was not found."));
        }

        return Result.Success(rooms);
    }

    private async Task<List<RoomResponse>?> LoadAsync(Guid conferenceId, CancellationToken cancellationToken)
    {
        var conferenceExists = await dbContext.Conferences
            .AnyAsync(c => c.Id == conferenceId && c.DeletedAt == null, cancellationToken);
        if (!conferenceExists)
        {
            return null;
        }

        return await dbContext.Rooms
            .Where(r => r.ConferenceId == conferenceId && r.DeletedAt == null)
            .OrderBy(r => r.Name)
            .Select(r => new RoomResponse(r.Id, r.Name, r.Capacity))
            .ToListAsync(cancellationToken);
    }
}
