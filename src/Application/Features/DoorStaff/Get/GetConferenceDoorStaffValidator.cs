using FluentValidation;

namespace Application.Features.DoorStaff.Get;

public sealed class GetConferenceDoorStaffValidator : AbstractValidator<GetConferenceDoorStaffQuery>
{
    public GetConferenceDoorStaffValidator()
    {
        RuleFor(x => x.ConferenceId)
            .NotEmpty();
    }
}
