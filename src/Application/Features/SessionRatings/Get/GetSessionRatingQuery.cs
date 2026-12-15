using Application.Abstractions.Messaging;
using Application.Features.SessionRatings.Rate;

namespace Application.Features.SessionRatings.Get;

public sealed record GetSessionRatingQuery(Guid ConferenceId, Guid SessionId) : IQuery<SessionRatingResponse>;
