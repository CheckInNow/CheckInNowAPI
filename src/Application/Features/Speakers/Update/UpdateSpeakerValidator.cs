using FluentValidation;

namespace Application.Features.Speakers.Update;

public sealed class UpdateSpeakerValidator : AbstractValidator<UpdateSpeakerCommand>
{
    public UpdateSpeakerValidator()
    {
        RuleFor(x => x.ConferenceId)
            .NotEmpty();

        RuleFor(x => x.SpeakerId)
            .NotEmpty();

        RuleFor(x => x.FirstName)
            .NotEmpty()
            .MaximumLength(100)
            .When(x => x.FirstName is not null);

        RuleFor(x => x.LastName)
            .NotEmpty()
            .MaximumLength(100)
            .When(x => x.LastName is not null);

        RuleFor(x => x.Bio)
            .MaximumLength(1000);
    }
}
