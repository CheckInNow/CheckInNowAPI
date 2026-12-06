using Application.Abstractions.Messaging;

namespace Application.Features.Rooms.Update;

public sealed record UpdateRoomCommand(Guid ConferenceId, Guid RoomId, string? Name, int? Capacity) : ICommand;
