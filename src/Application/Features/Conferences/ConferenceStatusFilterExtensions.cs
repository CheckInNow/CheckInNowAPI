using Domain.Entities;

namespace Application.Features.Conferences;

internal static class ConferenceStatusFilterExtensions
{
    public static IQueryable<Conference> WhereStatus(
        this IQueryable<Conference> conferences, ConferenceStatusFilter status, DateTimeOffset now) =>
        status switch
        {
            ConferenceStatusFilter.Upcoming => conferences.Where(c => c.EndDate > now),
            ConferenceStatusFilter.Past => conferences.Where(c => c.EndDate <= now),
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
        };

    public static IOrderedQueryable<Conference> OrderByStatus(
        this IQueryable<Conference> conferences, ConferenceStatusFilter status) =>
        status switch
        {
            ConferenceStatusFilter.Upcoming => conferences.OrderBy(c => c.StartDate).ThenBy(c => c.Id),
            ConferenceStatusFilter.Past => conferences.OrderByDescending(c => c.StartDate).ThenBy(c => c.Id),
            _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
        };
}
