using Application.Abstractions.Messaging;
using Domain.Common;

namespace Application.Features.Conferences.GetAll;

public sealed record GetAllConferencesQuery(int Page = 1, int PageSize = 10, ConferenceStatusFilter? Status = null)
    : IQuery<PagedResult<ConferenceListItemResponse>>;

public sealed record ConferenceListItemResponse(
    Guid Id, string Name, DateTimeOffset StartDate, DateTimeOffset EndDate,
    string Location, int ParticipantLimit);
