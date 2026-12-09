using System.Text;
using Application.Abstractions.Messaging;
using Domain.Common;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace Application.Features.Identity.ResetPassword;

public sealed class ResetPasswordCommandHandler(UserManager<ApplicationUser> userManager) : ICommandHandler<ResetPasswordCommand>
{
    private static readonly Error InvalidToken =
        Error.Validation("Auth.InvalidResetToken", "The password reset link is invalid or has expired.");

    public async Task<Result> Handle(ResetPasswordCommand command, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(command.UserId.ToString());

        // Unknown and banned accounts get the same error as a bad token, so nothing about the account is revealed.
        if (user is null || user.LockoutEnd == DateTimeOffset.MaxValue)
        {
            return Result.Failure(InvalidToken);
        }

        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(command.Token));
        }
        catch (FormatException)
        {
            return Result.Failure(InvalidToken);
        }

        var isTokenValid = await userManager.VerifyUserTokenAsync(
            user,
            userManager.Options.Tokens.PasswordResetTokenProvider,
            UserManager<ApplicationUser>.ResetPasswordTokenPurpose,
            token);
        if (!isTokenValid)
        {
            return Result.Failure(InvalidToken);
        }

        // Applied before ResetPasswordAsync so they are saved together with the new password in one update.
        // Old sessions stop working: the refresh token is revoked.
        user.RefreshToken = null;
        user.RefreshTokenExpiryTime = null;
        // Opening the link proves access to the mailbox.
        user.EmailConfirmed = true;
        // Lifts a temporary lockout after failed logins; a ban was rejected above and is never lifted here.
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;

        var result = await userManager.ResetPasswordAsync(user, token, command.NewPassword);
        if (result.Succeeded)
        {
            return Result.Success();
        }

        if (result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken)))
        {
            return Result.Failure(InvalidToken);
        }

        return Result.Failure(Error.Validation(
            "Auth.InvalidPassword",
            string.Join(" ", result.Errors.Select(e => e.Description))));
    }
}
