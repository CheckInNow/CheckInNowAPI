using Application.Abstractions.Messaging;

namespace Application.Features.DoorStaff.Add;

public sealed record AddConferenceDoorStaffCommand(Guid ConferenceId, string Email) : ICommand;
