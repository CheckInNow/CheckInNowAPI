using Application.Abstractions.Messaging;

namespace Application.Features.FavouriteSessions.Delete;

public sealed record DeleteFavouriteSessionCommand(Guid ConferenceId, Guid SessionId) : ICommand;
