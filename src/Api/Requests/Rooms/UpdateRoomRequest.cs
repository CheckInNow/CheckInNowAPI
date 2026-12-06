namespace Api.Requests.Rooms;

public sealed record UpdateRoomRequest(string? Name, int? Capacity);
