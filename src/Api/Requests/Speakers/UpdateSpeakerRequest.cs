namespace Api.Requests.Speakers;

public sealed record UpdateSpeakerRequest(string? FirstName, string? LastName, string? Bio);
