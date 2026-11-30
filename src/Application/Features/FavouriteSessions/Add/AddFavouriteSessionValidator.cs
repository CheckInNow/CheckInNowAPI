using FluentValidation;

namespace Application.Features.FavouriteSessions.Add;

public sealed class AddFavouriteSessionValidator : AbstractValidator<AddFavouriteSessionCommand>
{
    public AddFavouriteSessionValidator()
    {
        RuleFor(x => x.ConferenceId)
            .NotEmpty();

        RuleFor(x => x.SessionId)
            .NotEmpty();
    }
}
