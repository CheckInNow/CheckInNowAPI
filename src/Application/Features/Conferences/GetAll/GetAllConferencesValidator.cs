using FluentValidation;

namespace Application.Features.Conferences.GetAll;

public sealed class GetAllConferencesValidator : AbstractValidator<GetAllConferencesQuery>
{
    public GetAllConferencesValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum();

        RuleFor(x => x.Search)
            .MaximumLength(256);
    }
}
