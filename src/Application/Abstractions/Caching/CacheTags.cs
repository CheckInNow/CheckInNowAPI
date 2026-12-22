namespace Application.Abstractions.Caching;

public static class CacheTags
{
    public const string Conferences = "conferences";

    public static string Conference(Guid conferenceId) => $"conference:{conferenceId}";
}
