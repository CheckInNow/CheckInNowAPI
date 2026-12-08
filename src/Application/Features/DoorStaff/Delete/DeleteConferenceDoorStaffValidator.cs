using FluentValidation;

namespace Application.Features.DoorStaff.Delete;

public sealed class DeleteConferenceDoorStaffValidator : AbstractValidator<DeleteConferenceDoorStaffCommand>
{
    public DeleteConferenceDoorStaffValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.ConferenceId)
            .NotEmpty();
    }
}
