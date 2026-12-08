using System.Text;
using Application.Abstractions.Email;
using Application.Abstractions.Messaging;
using Application.Abstractions.Shared;
using Domain.Common;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;

namespace Application.Features.Identity.ForgotPassword;

public sealed class ForgotPasswordCommandHandler(
    UserManager<ApplicationUser> userManager,
    IFrontendLinkBuilder linkBuilder,
    IEmailSender emailSender,
    ILogger<ForgotPasswordCommandHandler> logger) : ICommandHandler<ForgotPasswordCommand>
{
    public const string ResetPasswordAction = "reset-password";

    public async Task<Result> Handle(ForgotPasswordCommand command, CancellationToken cancellationToken = default)
    {
        // Always succeeds so the endpoint does not reveal whether an account exists.
        var user = await userManager.FindByEmailAsync(command.Email);
        if (user is null || user.LockoutEnd == DateTimeOffset.MaxValue)
        {
            return Result.Success();
        }

        try
        {
            await SendResetEmailAsync(user);
        }
        catch (Exception ex)
        {
            // Swallowed on purpose: a failure here must not reveal that the account exists.
            logger.LogError(ex, "Failed to send password reset email to user {UserId}", user.Id);
        }

        return Result.Success();
    }

    private async Task SendResetEmailAsync(ApplicationUser user)
    {
        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var link = linkBuilder.BuildFrontendLinkForEmail(ResetPasswordAction, user.Email!, encodedToken);

        const string subject = "Reset your password - CheckInNow";
        var text = $"Hi {user.FirstName},\n\nWe received a request to reset your password. Set a new password by opening this link:\n{link}\n\nThe link expires in 1 hour. If you did not request a password reset, you can ignore this email.";
        var html = $"""
            <p>Hi {System.Net.WebUtility.HtmlEncode(user.FirstName)},</p>
            <p>We received a request to reset your password. Set a new password by clicking the link below:</p>
            <p><a href="{System.Net.WebUtility.HtmlEncode(link)}">Reset password</a></p>
            <p>The link expires in 1 hour. If you did not request a password reset, you can ignore this email.</p>
            """;

        await emailSender.SendEmailAsync(user.Email!, subject, text, html);
    }
}
