using Application.Abstractions.Messaging;

namespace Application.Features.Identity.GetCurrentUser;

public sealed record GetCurrentUserQuery : IQuery<CurrentUserResponse>;

public sealed record CurrentUserResponse(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    List<string> Roles,
    bool EmailConfirmed,
    bool HasPassword);
