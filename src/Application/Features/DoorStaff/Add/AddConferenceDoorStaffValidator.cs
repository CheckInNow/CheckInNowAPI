using FluentValidation;

namespace Application.Features.DoorStaff.Add;

public sealed class AddConferenceDoorStaffValidator : AbstractValidator<AddConferenceDoorStaffCommand>
{
    public AddConferenceDoorStaffValidator()
    {
        RuleFor(x => x.ConferenceId)
            .NotEmpty();

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();
    }
}
