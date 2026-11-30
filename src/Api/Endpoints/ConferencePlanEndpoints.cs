using Api.Extensions;
using Api.Requests.ConferencePlans;
using Application.Features.FavouriteSessions.Add;
using Application.Features.FavouriteSessions.Delete;
using Application.Features.FavouriteSessions.Get;
using Domain.Common;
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
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization();

        group.MapDelete("/sessions/{sessionId:guid}", DeleteFromFavourite)
            .WithName("DeleteFavouriteSession")
            .WithSummary("Removes session from favourites")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();

        group.MapGet("/", GetConferencePlan)
            .WithName("GetConferencePlan")
            .WithSummary("Gets conference plan")
            .Produces<PagedResult<GetFavouriteSessionsListItem>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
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

    private static async Task<IResult> DeleteFromFavourite(
        [FromRoute] Guid conferenceId,
        [FromRoute] Guid sessionId,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteFavouriteSessionCommand(conferenceId, sessionId), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemDetails();
    }

    private static async Task<IResult> GetConferencePlan(
        [FromRoute] Guid conferenceId,
        [FromServices] ISender sender,
        [AsParameters] GetConferencePlanRequest request,
        CancellationToken cancellationToken
        )
    {
        var result = await sender.Send(new GetFavouriteSessionsQuery(conferenceId, request.Page, request.PageSize), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemDetails();
    }
}
