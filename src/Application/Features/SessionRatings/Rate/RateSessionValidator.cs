using FluentValidation;

namespace Application.Features.SessionRatings.Rate;

public sealed class RateSessionValidator : AbstractValidator<RateSessionCommand>
{
    public RateSessionValidator()
    {
        RuleFor(c => c.Value)
            .InclusiveBetween(1, 5);
    }
}
