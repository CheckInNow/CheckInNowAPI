using FluentValidation;

namespace Application.Features.FavouriteSessions.Delete;

public sealed class DeleteFavouriteSessionValidator : AbstractValidator<DeleteFavouriteSessionCommand>
{
    public DeleteFavouriteSessionValidator()
    {
        RuleFor(x => x.ConferenceId)
            .NotEmpty();

        RuleFor(x => x.SessionId)
            .NotEmpty();
    }
}
