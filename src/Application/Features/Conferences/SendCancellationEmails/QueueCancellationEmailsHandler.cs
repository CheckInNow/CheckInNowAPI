using Application.Abstractions.Data;
using Application.Abstractions.Messaging;
using Application.Features.Conferences.Delete;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Application.Features.Conferences.SendCancellationEmails;

public sealed class QueueCancellationEmailsHandler(
    IAppDbContext dbContext,
    IDomainEventQueue domainEventQueue) : INotificationHandler<ConferenceCancelledEvent>
{
    public async Task Handle(ConferenceCancelledEvent notification, CancellationToken cancellationToken)
    {
        var participantIds = await dbContext.Registrations
            .Where(r => r.ConferenceId == notification.ConferenceId)
            .Select(r => r.UserId)
            .ToListAsync(cancellationToken);

        foreach (var participantId in participantIds)
        {
            domainEventQueue.Add(new CancellationEmailRequestedEvent(notification.ConferenceId, participantId));
        }

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
