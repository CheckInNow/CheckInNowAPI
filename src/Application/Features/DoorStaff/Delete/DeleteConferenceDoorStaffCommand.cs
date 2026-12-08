using Application.Abstractions.Messaging;

namespace Application.Features.DoorStaff.Delete;

public sealed record DeleteConferenceDoorStaffCommand(Guid ConferenceId, Guid UserId) : ICommand;
