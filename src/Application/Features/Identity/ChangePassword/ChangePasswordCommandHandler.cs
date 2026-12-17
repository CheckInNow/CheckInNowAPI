using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Application.Features.Identity.ChangePassword;

public sealed class ChangePasswordCommandHandler(
    ICurrentUser currentUser,
    ITokenService tokenService,
    UserManager<ApplicationUser> userManager) : ICommandHandler<ChangePasswordCommand, TokenResponse>
{
    public async Task<Result<TokenResponse>> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure<TokenResponse>(Error.Forbidden("Auth.Forbidden", "Current user could not be determined."));
        }

        var user = await userManager.FindByIdAsync(currentUser.UserId.Value.ToString());

        if (user is null)
        {
            return Result.Failure<TokenResponse>(Error.NotFound("User.NotFound", $"User with ID {currentUser.UserId.Value} not found"));
        }

        if (await userManager.IsLockedOutAsync(user))
        {
            return Result.Failure<TokenResponse>(Error.Forbidden("Auth.LockedOut", "Account is locked out."));
        }

        var hasPassword = await userManager.HasPasswordAsync(user);

        if (hasPassword && string.IsNullOrWhiteSpace(request.CurrentPassword))
        {
            return Result.Failure<TokenResponse>(Error.Validation("Auth.CurrentPasswordRequired", "Current password is required."));
        }

        IdentityResult result;

        if (hasPassword)
        {
            result = await userManager.ChangePasswordAsync(user, request.CurrentPassword!, request.NewPassword);
        }
        else
        {
            result = await userManager.AddPasswordAsync(user, request.NewPassword);
        }

        if (result.Succeeded)
        {
            var tokens = await tokenService.GenerateTokenAsync(user, cancellationToken);
            return Result.Success(tokens);
        }

        if (result.Errors.Any(e => e.Code == "PasswordMismatch"))
        {
            await userManager.AccessFailedAsync(user);
            return Result.Failure<TokenResponse>(Error.Validation("Auth.InvalidCurrentPassword", "Current password is invalid."));
        }

        return Result.Failure<TokenResponse>(Error.Validation("Auth.InvalidPassword",
        string.Join(" ", result.Errors.Select(e => e.Description))));
    }
}
