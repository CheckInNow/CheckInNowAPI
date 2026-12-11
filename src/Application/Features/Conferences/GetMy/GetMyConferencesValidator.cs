using FluentValidation;

namespace Application.Features.Conferences.GetMy;

public sealed class GetMyConferencesValidator : AbstractValidator<GetMyConferencesQuery>
{
    public GetMyConferencesValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum();

        RuleFor(x => x.Search)
            .MaximumLength(256);
    }
}
