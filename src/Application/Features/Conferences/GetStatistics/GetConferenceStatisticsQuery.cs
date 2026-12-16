using Application.Abstractions.Messaging;

namespace Application.Features.Conferences.GetStatistics;

public sealed record GetConferenceStatisticsQuery(Guid ConferenceId) : IQuery<ConferenceStatisticsResponse>;

public sealed record ConferenceStatisticsResponse(
    Guid ConferenceId,
    int RegistrationsCount,
    int CheckedInCount,
    double AttendancePercentage,
    IReadOnlyList<SessionStatisticsResponse> Sessions);

public sealed record SessionStatisticsResponse(
    Guid SessionId,
    string Title,
    int CheckedInCount,
    double AttendancePercentage,
    double? AverageRating,
    int RatingsCount);
