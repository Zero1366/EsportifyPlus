using System.Collections.Concurrent;
using Esportify.Api.Services;

namespace Esportify.Api.Tests;

internal sealed record CapturedTestEmail(
    string Recipient,
    string Subject,
    string Body);

internal sealed class TestEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<CapturedTestEmail> _messages = new();

    public IReadOnlyCollection<CapturedTestEmail> Messages =>
        _messages.ToArray();

    public Task<bool> SendAsync(
        string recipient,
        string subject,
        string textBody,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _messages.Enqueue(new CapturedTestEmail(
            recipient,
            subject,
            textBody));
        return Task.FromResult(true);
    }
}