using Application.Abstractions.Identity;
using Application.Abstractions.Messaging;

namespace Application.Features.Identity.ChangePassword;

public sealed record ChangePasswordCommand(
    string? CurrentPassword,
    string NewPassword,
    string ConfirmPassword) : ICommand<TokenResponse>;
