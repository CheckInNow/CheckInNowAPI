using Application.Features.Identity.EmailConfirmation;
using Domain.Entities;
using MediatR;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Application.Features.Identity.Register;

public sealed class UserRegisteredHandler(
    UserManager<ApplicationUser> userManager,
    EmailConfirmationSender confirmationSender,
    ILogger<UserRegisteredHandler> logger) : INotificationHandler<UserRegisteredEvent>
{
    public async Task Handle(UserRegisteredEvent notification, CancellationToken cancellationToken)
    {
        var user = await userManager.FindByIdAsync(notification.UserId.ToString());
        if (user is null)
        {
            logger.LogWarning("Cannot send confirmation email: user {UserId} not found", notification.UserId);
            return;
        }

        await confirmationSender.SendAsync(user);
    }
}
