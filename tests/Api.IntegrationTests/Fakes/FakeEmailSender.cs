using System.Collections.Concurrent;
using Application.Abstractions.Email;

namespace IntegrationTests.Fakes;

internal sealed class FakeEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<string> _receivers = new();
    private readonly ConcurrentDictionary<string, int> _failuresLeft = new();

    public IReadOnlyCollection<string> Receivers => _receivers;

    public void FailNext(string receiver, int times)
    {
        _failuresLeft[receiver] = times;
    }

    public Task SendEmailAsync(string receiver, string subject, string text, string html)
    {
        if (_failuresLeft.TryGetValue(receiver, out var failuresLeft) && failuresLeft > 0)
        {
            _failuresLeft[receiver] = failuresLeft - 1;
            throw new InvalidOperationException($"Sending to {receiver} failed.");
        }

        _receivers.Enqueue(receiver);
        return Task.CompletedTask;
    }
}
