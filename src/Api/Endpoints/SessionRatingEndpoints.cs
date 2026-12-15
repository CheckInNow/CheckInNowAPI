using Api.Extensions;
using Api.Requests.SessionRatings;
using Application.Features.SessionRatings.Get;
using Application.Features.SessionRatings.Rate;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Endpoints;

public static class SessionRatingEndpoints
{
    public static void MapSessionRatingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/conferences/{conferenceId:guid}/sessions/{sessionId:guid}/rating")
            .WithTags("Session Ratings");

        group.MapPut("/", RateSession)
            .WithName("RateSession")
            .WithSummary("Rates a session or replaces the existing rating")
            .WithDescription("Only a participant with a check-in for the session can rate it, and only after the session has ended. The value must be between 1 and 5.")
            .Produces<SessionRatingResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization();

        group.MapGet("/", GetSessionRating)
            .WithName("GetSessionRating")
            .WithSummary("Gets the current user's rating of a session")
            .Produces<SessionRatingResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization();
    }

    private static async Task<IResult> RateSession(
        [FromRoute] Guid conferenceId,
        [FromRoute] Guid sessionId,
        [FromBody] RateSessionRequest request,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new RateSessionCommand(conferenceId, sessionId, request.Value), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemDetails();
    }

    private static async Task<IResult> GetSessionRating(
        [FromRoute] Guid conferenceId,
        [FromRoute] Guid sessionId,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSessionRatingQuery(conferenceId, sessionId), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemDetails();
    }
}
