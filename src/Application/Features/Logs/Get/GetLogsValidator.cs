using FluentValidation;

namespace Application.Features.Logs.Get;

public sealed class GetLogsValidator : AbstractValidator<GetLogsQuery>
{
    public static readonly TimeSpan MaxRange = TimeSpan.FromDays(7);

    private static readonly string[] Levels = ["trace", "debug", "info", "warn", "error", "critical", "fatal"];

    public GetLogsValidator()
    {
        RuleFor(x => x.Limit)
            .InclusiveBetween(1, 500);

        RuleFor(x => x.Search)
            .MaximumLength(256)
            .Must(search => !search!.Contains('`') && !search.Any(char.IsControl))
            .When(x => x.Search is not null)
            .WithMessage("Search cannot contain backticks or control characters.");

        RuleFor(x => x.Level)
            .Must(level => Levels.Contains(level!.ToLowerInvariant()))
            .When(x => x.Level is not null)
            .WithMessage($"Level must be one of: {string.Join(", ", Levels)}.");

        RuleFor(x => x.From)
            .LessThan(x => x.To)
            .When(x => x.From is not null && x.To is not null)
            .WithMessage("'From' must be earlier than 'To'.");

        RuleFor(x => x.From)
            .Must((query, from) => (query.To ?? DateTimeOffset.UtcNow) - from!.Value <= MaxRange)
            .When(x => x.From is not null)
            .WithMessage($"The requested time range cannot exceed {MaxRange.TotalDays:0} days.");
    }
}
