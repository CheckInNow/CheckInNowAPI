using Application.Abstractions.Shared;
using Microsoft.Extensions.Configuration;

namespace Infrastructure.Shared;

public sealed class FrontendLinkBuilder(IConfiguration configuration) : IFrontendLinkBuilder
{
    public string BuildFrontendLink(string action, Guid userId, string token)
    {
        // /confirm-email, /reset-password etc
        return $"{GetFrontendUrl()}/{action}?userId={userId}&token={token}";
    }

    public string BuildFrontendLinkForEmail(string action, string email, string token)
    {
        return $"{GetFrontendUrl()}/{action}?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
    }

    private string GetFrontendUrl() =>
        configuration["Cors:Origin"]?.TrimEnd('/')
            ?? throw new InvalidOperationException("Cors:Origin is not configured");
}
