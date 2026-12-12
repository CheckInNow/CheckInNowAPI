using Application.Abstractions.Messaging;
using Domain.Common;

namespace Application.Features.Conferences.GetMy;

public sealed record GetMyConferencesQuery(
    int Page = 1,
    int PageSize = 10,
    ConferenceStatusFilter? Status = null,
    string? Search = null)
    : IQuery<PagedResult<ConferenceListItemResponse>>;
