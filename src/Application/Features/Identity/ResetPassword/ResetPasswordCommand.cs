using Application.Abstractions.Messaging;

namespace Application.Features.Identity.ResetPassword;

public sealed record ResetPasswordCommand(Guid UserId, string Token, string NewPassword) : ICommand;
