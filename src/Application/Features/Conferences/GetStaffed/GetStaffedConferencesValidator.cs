using FluentValidation;

namespace Application.Features.Conferences.GetStaffed;

public sealed class GetStaffedConferencesValidator : AbstractValidator<GetStaffedConferencesQuery>
{
    public GetStaffedConferencesValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum();

        RuleFor(x => x.Search)
            .MaximumLength(256);
    }
}
