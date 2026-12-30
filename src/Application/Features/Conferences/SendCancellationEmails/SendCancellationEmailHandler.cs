using System.Globalization;
using System.Net;
using Application.Abstractions.Data;
using Application.Abstractions.Email;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Application.Features.Conferences.SendCancellationEmails;

public sealed class SendCancellationEmailHandler(
    IAppDbContext dbContext,
    IEmailSender emailSender,
    ILogger<SendCancellationEmailHandler> logger) : INotificationHandler<CancellationEmailRequestedEvent>
{
    public async Task Handle(CancellationEmailRequestedEvent notification, CancellationToken cancellationToken)
    {
        var conference = await dbContext.Conferences
            .Where(c => c.Id == notification.ConferenceId)
            .Select(c => new { c.Name, c.StartDate, c.EndDate, c.Location })
            .FirstOrDefaultAsync(cancellationToken);

        var participant = await dbContext.Users
            .Where(u => u.Id == notification.UserId)
            .Select(u => new { u.FirstName, Email = u.Email! })
            .FirstOrDefaultAsync(cancellationToken);

        if (conference is null || participant is null)
        {
            logger.LogWarning(
                "Cannot send cancellation email: conference {ConferenceId} or user {UserId} not found",
                notification.ConferenceId,
                notification.UserId);
            return;
        }

        var start = conference.StartDate.ToUniversalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);
        var end = conference.EndDate.ToUniversalTime().ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);

        var subject = $"{conference.Name} has been cancelled - CheckInNow";
        var text = $"Hi {participant.FirstName},\n\n"
            + $"The conference {conference.Name} ({start} - {end}, {conference.Location}) has been cancelled. "
            + "Your registration and ticket are no longer valid.";
        var html = $"""
            <p>Hi {WebUtility.HtmlEncode(participant.FirstName)},</p>
            <p>The conference <strong>{WebUtility.HtmlEncode(conference.Name)}</strong> has been cancelled.</p>
            <p>{start} - {end}<br>{WebUtility.HtmlEncode(conference.Location)}</p>
            <p>Your registration and ticket are no longer valid.</p>
            """;

        await emailSender.SendEmailAsync(participant.Email, subject, text, html);
    }
}
