using Domain.Entities;
using Infrastructure.Outbox;
using Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.BackgroundServices;

public sealed class OutboxProcessingService(
    IServiceScopeFactory scopeFactory,
    IOptions<OutboxOptions> options,
    TimeProvider timeProvider,
    ILogger<OutboxProcessingService> logger) : BackgroundService
{
    private const string BeforePublishSavepoint = "before_publish";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessAvailableMessagesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error during outbox processing");
            }

            await Task.Delay(options.Value.PollingInterval, timeProvider, stoppingToken);
        }
    }

    private async Task ProcessAvailableMessagesAsync(CancellationToken cancellationToken)
    {
        var hasMoreMessages = true;

        while (hasMoreMessages)
        {
            hasMoreMessages = await ProcessNextMessageAsync(cancellationToken);
        }
    }

    public async Task<bool> ProcessNextMessageAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var strategy = context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(
            ct => LockAndProcessNextMessageAsync(context, publisher, ct),
            cancellationToken);
    }

    private async Task<bool> LockAndProcessNextMessageAsync(AppDbContext context, IPublisher publisher, CancellationToken cancellationToken)
    {
        context.ChangeTracker.Clear();

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var message = await GetAndLockNextMessageAsync(context, cancellationToken);

        if (message is null)
        {
            //no messages found
            return false;
        }

        await transaction.CreateSavepointAsync(BeforePublishSavepoint, cancellationToken);

        try
        {
            var domainEvent = OutboxEventTypes.Deserialize(message.Type, message.Payload);
            await publisher.Publish(domainEvent, cancellationToken);

            message.ProcessedAt = DateTimeOffset.UtcNow;
            message.Error = null;
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            await transaction.RollbackToSavepointAsync(BeforePublishSavepoint, cancellationToken);
            await SaveFailureAsync(context, message, ex, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    private async Task<OutboxMessage?> GetAndLockNextMessageAsync(AppDbContext context, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var maxAttempts = options.Value.MaxAttempts;

        var messages = await context.OutboxMessages
            .FromSql($"""
                SELECT * FROM "OutboxMessages"
                WHERE "ProcessedAt" IS NULL
                  AND "NextAttemptAt" <= {now}
                  AND "Attempts" < {maxAttempts}
                ORDER BY "NextAttemptAt"
                LIMIT 1
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(cancellationToken);

        return messages.SingleOrDefault();
    }

    private async Task SaveFailureAsync(AppDbContext context, OutboxMessage message, Exception failure, CancellationToken cancellationToken)
    {
        context.ChangeTracker.Clear();

        var attempts = message.Attempts + 1;
        var nextAttemptAt = DateTimeOffset.UtcNow + OutboxRetryPolicy.GetDelay(attempts);
        var error = $"{failure.GetType().Name}: {failure.Message}";

        if (error.Length > OutboxOptions.ErrorMaxLength)
        {
            error = error.Substring(0, OutboxOptions.ErrorMaxLength);
        }

        await context.OutboxMessages
            .Where(m => m.Id == message.Id)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(m => m.Attempts, attempts)
                .SetProperty(m => m.NextAttemptAt, nextAttemptAt)
                .SetProperty(m => m.Error, error),
                cancellationToken);

        if (attempts >= options.Value.MaxAttempts)
        {
            logger.LogError(failure, "Outbox message {MessageId} of type {Type} failed {Attempts} times and will not be retried",
                message.Id, message.Type, attempts);
            return;
        }

        logger.LogWarning(failure, "Outbox message {MessageId} of type {Type} failed (attempt {Attempts}), next attempt at {NextAttemptAt}",
            message.Id, message.Type, attempts, nextAttemptAt);
    }
}
