using FluentValidation;

namespace Application.Features.FavouriteSessions.Add;

public class AddFavouriteSessionValidator : AbstractValidator<AddFavouriteSessionCommand>
{
    public AddFavouriteSessionValidator()
    {
        RuleFor(x => x.ConferenceId)
            .NotEmpty();

        RuleFor(x => x.SessionId)
            .NotEmpty();
    }
}
