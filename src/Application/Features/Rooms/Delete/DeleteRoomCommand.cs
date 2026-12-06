using Application.Abstractions.Messaging;

namespace Application.Features.Rooms.Delete;

public sealed record DeleteRoomCommand(Guid ConferenceId, Guid RoomId) : ICommand;
