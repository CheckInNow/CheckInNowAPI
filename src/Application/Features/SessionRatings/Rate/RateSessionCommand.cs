using Application.Abstractions.Messaging;

namespace Application.Features.SessionRatings.Rate;

public sealed record RateSessionCommand(Guid ConferenceId, Guid SessionId, int Value) : ICommand<SessionRatingResponse>;

public sealed record SessionRatingResponse(Guid SessionId, int Value, DateTimeOffset RatedAt);
