using Application.Abstractions.OAuth;

namespace IntegrationTests.Fakes;

internal sealed class FakeGoogleTokenVerifier : IGoogleTokenVerifier
{
    public Task<GoogleUserInfo?> ValidateAsync(string idToken, CancellationToken cancellationToken = default) =>
        Task.FromResult<GoogleUserInfo?>(null);
}
