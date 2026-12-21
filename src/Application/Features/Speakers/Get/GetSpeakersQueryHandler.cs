using Application.Abstractions.Caching;
using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Speakers.Get;

public sealed class GetSpeakersQueryHandler(IAppDbContext dbContext, ICacheService cache) : IQueryHandler<GetSpeakersQuery, List<SpeakerResponse>>
{
    public async Task<Result<List<SpeakerResponse>>> Handle(GetSpeakersQuery query, CancellationToken cancellationToken = default)
    {
        var speakers = await cache.GetOrCreateAsync(
            $"conference:{query.ConferenceId}:speakers",
            ct => LoadAsync(query.ConferenceId, ct),
            [CacheTags.Conference(query.ConferenceId)],
            expiration: null,
            cancellationToken);

        if (speakers is null)
        {
            return Result.Failure<List<SpeakerResponse>>(
                Error.NotFound("Conference.NotFound", $"Conference with ID '{query.ConferenceId}' was not found."));
        }

        return Result.Success(speakers);
    }

    private async Task<List<SpeakerResponse>?> LoadAsync(Guid conferenceId, CancellationToken cancellationToken)
    {
        var conferenceExists = await dbContext.Conferences
            .AnyAsync(c => c.Id == conferenceId && c.DeletedAt == null, cancellationToken);
        if (!conferenceExists)
        {
            return null;
        }

        return await dbContext.Speakers
            .Where(s => s.ConferenceId == conferenceId && s.DeletedAt == null)
            .OrderBy(s => s.LastName)
            .ThenBy(s => s.FirstName)
            .Select(s => new SpeakerResponse(s.Id, s.FirstName, s.LastName, s.Bio))
            .ToListAsync(cancellationToken);
    }
}
