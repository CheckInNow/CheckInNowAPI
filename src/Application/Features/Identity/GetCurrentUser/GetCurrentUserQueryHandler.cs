using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;
using Domain.Common;
using Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace Application.Features.Identity.GetCurrentUser;

public sealed class GetCurrentUserQueryHandler(UserManager<ApplicationUser> userManager, ICurrentUser currentUser)
    : IQueryHandler<GetCurrentUserQuery, CurrentUserResponse>
{
    public async Task<Result<CurrentUserResponse>> Handle(GetCurrentUserQuery query, CancellationToken cancellationToken = default)
    {
        if (currentUser.UserId is null)
        {
            return Result.Failure<CurrentUserResponse>(
                Error.Forbidden("Auth.Forbidden", "Current user could not be determined."));
        }

        var user = await userManager.FindByIdAsync(currentUser.UserId.Value.ToString());

        if (user is null)
        {
            return Result.Failure<CurrentUserResponse>(
                Error.NotFound("User.NotFound", "Current user was not found."));
        }

        var roles = await userManager.GetRolesAsync(user);
        var hasPassword = user.PasswordHash is not null;

        return Result.Success(new CurrentUserResponse(
            user.Id,
            user.Email!,
            user.FirstName,
            user.LastName,
            roles.OrderBy(r => r).ToList(),
            user.EmailConfirmed,
            hasPassword));
    }
}
