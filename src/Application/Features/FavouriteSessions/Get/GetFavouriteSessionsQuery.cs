using Application.Abstractions.Messaging;
using Domain.Common;

namespace Application.Features.FavouriteSessions.Get;

public sealed record GetFavouriteSessionsQuery(Guid ConferenceId, int Page = 1, int PageSize = 10) : IQuery<PagedResult<GetFavouriteSessionsListItem>>;

public sealed record GetFavouriteSessionsListItem(
    Guid Id,
    string Title,
    DateTimeOffset StartTime,
    DateTimeOffset EndTime,
    Guid RoomId,
    string RoomName,
    Guid SpeakerId,
    string SpeakerName,
    IReadOnlyList<ConflictingSession> ConflictsWith);
