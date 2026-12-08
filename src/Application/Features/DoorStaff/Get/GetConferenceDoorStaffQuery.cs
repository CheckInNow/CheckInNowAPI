using Application.Abstractions.Messaging;

namespace Application.Features.DoorStaff.Get;

public sealed record GetConferenceDoorStaffQuery(Guid ConferenceId) : IQuery<List<ConferenceDoorStaffResponse>>;

public sealed record ConferenceDoorStaffResponse(
    Guid UserId,
    string FirstName,
    string LastName,
    string Email,
    DateTimeOffset AddedAt);
