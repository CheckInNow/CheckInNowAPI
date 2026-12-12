using Application.Abstractions.Messaging;
using Domain.Common;

namespace Application.Features.Conferences.GetStaffed;

public sealed record GetStaffedConferencesQuery(
    int Page = 1,
    int PageSize = 10,
    ConferenceStatusFilter? Status = null,
    string? Search = null)
    : IQuery<PagedResult<ConferenceListItemResponse>>;
