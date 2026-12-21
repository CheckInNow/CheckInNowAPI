using Application.Abstractions.Identity;
using Domain.Common;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Application.Behaviors;

public sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger,
    ICurrentUser currentUser)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var response = await next(cancellationToken);

        if (response is Result { IsFailure: true, Error: { } error })
        {
            var userId = currentUser.UserId?.ToString() ?? "unknown";
            var level = error.Type == ErrorType.Failure ? LogLevel.Error : LogLevel.Warning;

            logger.Log(
                level,
                "{RequestName} failed for user {UserId} with {ErrorCode} ({ErrorType})",
                typeof(TRequest).Name,
                userId,
                error.Code,
                error.Type);
        }

        return response;
    }
}
