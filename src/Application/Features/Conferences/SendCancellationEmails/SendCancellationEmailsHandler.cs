using System.Globalization;
using System.Net;
using Application.Abstractions.Data;
using Application.Abstractions.Email;
using Application.Features.Conferences.Delete;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Application.Features.Conferences.SendCancellationEmails;

public sealed class SendCancellationEmailsHandler(
    IAppDbContext dbContext,
    IEmailSender emailSender,
    ILogger<SendCancellationEmailsHandler> logger) : INotificationHandler<ConferenceCancelledEvent>
{
    public async Task Handle(ConferenceCancelledEvent notification, CancellationToken cancellationToken)
    {
        var conference = await dbContext.Conferences
            .Where(c => c.Id == notification.ConferenceId)
            .Select(c => new CancelledConference(
                c.Id,
                c.Name,
                c.StartDate,
                c.EndDate,
                c.Location,
                c.Registrations
                    .Select(r => new CancelledConferenceParticipant(
                        r.UserId,
                        r.User.FirstName,
                        r.User.Email!)).ToList()))
            .FirstOrDefaultAsync(cancellationToken);

        if (conference is null)
        {
            logger.LogWarning("Cannot send cancellation emails: conference {ConferenceId} not found", notification.ConferenceId);
            return;
        }

        foreach (var participant in conference.Participants)
        {
            await SendCancellationAsync(conference, participant);
        }
    }

    private async Task SendCancellationAsync(CancelledConference conference, CancelledConferenceParticipant participant)
    {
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

        try
        {
            await emailSender.SendEmailAsync(participant.Email, subject, text, html);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Failed to send cancellation email for conference {ConferenceId} to user {UserId}",
                conference.Id,
                participant.UserId);
        }
    }
}
