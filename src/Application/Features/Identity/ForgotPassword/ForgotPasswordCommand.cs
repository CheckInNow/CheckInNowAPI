using Application.Abstractions.Messaging;

namespace Application.Features.Identity.ForgotPassword;

public sealed record ForgotPasswordCommand(string Email) : ICommand;
