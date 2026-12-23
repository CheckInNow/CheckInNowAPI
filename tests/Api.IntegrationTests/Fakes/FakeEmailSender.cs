using Application.Abstractions.Email;

namespace IntegrationTests.Fakes;

internal sealed class FakeEmailSender : IEmailSender
{
    public Task SendEmailAsync(string receiver, string subject, string text, string html) => Task.CompletedTask;
}
