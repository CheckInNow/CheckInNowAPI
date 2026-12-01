namespace Application.Features.FavouriteSessions;

public sealed record ConflictingSession(Guid Id, string Title, DateTimeOffset StartTime, DateTimeOffset EndTime);
