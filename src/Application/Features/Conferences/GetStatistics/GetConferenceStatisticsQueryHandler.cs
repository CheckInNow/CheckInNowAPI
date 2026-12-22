using Application.Abstractions.Caching;
using Application.Abstractions.Data;
using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Conferences.GetStatistics;

public sealed class GetConferenceStatisticsQueryHandler(IAppDbContext context, ICurrentUser currentUser, ICacheService cache) : IQueryHandler<GetConferenceStatisticsQuery, ConferenceStatisticsResponse>
{
    public async Task<Result<ConferenceStatisticsResponse>> Handle(GetConferenceStatisticsQuery query, CancellationToken cancellationToken)
    {
        var organizerId = await context.Conferences
            .Where(c => c.Id == query.ConferenceId && c.DeletedAt == null)
            .Select(c => (Guid?)c.OrganizerId)
            .SingleOrDefaultAsync(cancellationToken);

        if (organizerId is null)
        {
            return Result.Failure<ConferenceStatisticsResponse>(Error.NotFound("Conference.NotFound", $"Conference with ID '{query.ConferenceId}' was not found."));
        }

        if (organizerId != currentUser.UserId)
        {
            return Result.Failure<ConferenceStatisticsResponse>(Error.Forbidden("Conference.Forbidden", "Only the owner can see statistics of this conference."));
        }

        var statistics = await cache.GetOrCreateAsync(
            $"conference:{query.ConferenceId}:statistics",
            ct => LoadAsync(query.ConferenceId, ct),
            [CacheTags.Conference(query.ConferenceId)],
            CacheDurations.Statistics,
            cancellationToken);

        return Result.Success(statistics);
    }

    private async Task<ConferenceStatisticsResponse> LoadAsync(Guid conferenceId, CancellationToken cancellationToken)
    {
        var conference = await context.Conferences
            .Where(c => c.Id == conferenceId)
            .Select(c => new
            {
                RegistrationsCount = c.Registrations.Count(),
                CheckedInCount = c.Registrations.Count(r => r.ConferenceCheckIn != null)
            })
            .SingleAsync(cancellationToken);

        var sessions = await context.Sessions
            .Where(s => s.ConferenceId == conferenceId && s.DeletedAt == null)
            .OrderBy(s => s.StartTime)
            .Select(s => new
            {
                s.Id,
                s.Title,
                CheckedInCount = s.SessionCheckIns.Count(),
                AverageRating = s.SessionRatings.Average(r => (double?)r.Value),
                RatingsCount = s.SessionRatings.Count()
            })
            .ToListAsync(cancellationToken);

        return new ConferenceStatisticsResponse(
            conferenceId,
            conference.RegistrationsCount,
            conference.CheckedInCount,
            AttendancePercentage: CalculatePercentage(conference.CheckedInCount, conference.RegistrationsCount),
            sessions.Select(s => new SessionStatisticsResponse(
                s.Id,
                s.Title,
                s.CheckedInCount,
                AttendancePercentage: CalculatePercentage(s.CheckedInCount, conference.CheckedInCount),
                s.AverageRating,
                s.RatingsCount))
            .ToList());
    }

    private static double CalculatePercentage(int part, int total)
    {
        return total == 0 ? 0 : Math.Round(100.0 * part / total, 1);
    }
}
