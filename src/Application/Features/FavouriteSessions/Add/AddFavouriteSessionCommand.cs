using Application.Abstractions.Messaging;

namespace Application.Features.FavouriteSessions.Add;

public sealed record AddFavouriteSessionCommand(Guid ConferenceId, Guid SessionId) : ICommand;
