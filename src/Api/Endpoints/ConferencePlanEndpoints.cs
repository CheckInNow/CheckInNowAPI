using Api.Extensions;
using Application.Features.FavouriteSessions.Add;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Endpoints;

public static class ConferencePlanEndpoints
{
    public static void MapConferencePlanEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/conferences/{conferenceId:guid}/plan")
            .WithTags("Conference Plan");

        group.MapPut("/sessions/{sessionId:guid}", AddToFavourite)
            .WithName("AddFavouriteSession")
            .WithSummary("Adds session to favourites")
            .RequireAuthorization();
    }

    private static async Task<IResult> AddToFavourite(
        [FromRoute] Guid conferenceId,
        [FromRoute] Guid sessionId,
        [FromServices] ISender sender,
        CancellationToken cancellationToken
        )
    {
        var result = await sender.Send(new AddFavouriteSessionCommand(conferenceId, sessionId), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemDetails();
    }
}
