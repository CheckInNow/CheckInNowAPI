using Api.Extensions;
using Api.Requests.Speakers;
using Application.Features.Speakers.Create;
using Application.Features.Speakers.Delete;
using Application.Features.Speakers.Get;
using Application.Features.Speakers.Update;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Endpoints;

public static class SpeakerEndpoints
{
    public static void MapSpeakerEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/conferences/{conferenceId:guid}/speakers")
            .WithTags("Speakers");

        group.MapGet("/", GetSpeakers)
            .WithName("GetSpeakers")
            .WithSummary("Get the speakers of a conference.")
            .Produces<List<SpeakerResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .AllowAnonymous();

        group.MapPost("/", CreateSpeaker)
            .WithName("CreateSpeaker")
            .WithSummary("Add a speaker to a conference. Only the conference owner can do this.")
            .Produces<CreateSpeakerResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization("Organizer");

        group.MapPatch("/{speakerId:guid}", UpdateSpeaker)
            .WithName("UpdateSpeaker")
            .WithSummary("Partially update a speaker. An empty bio clears it. Only the conference owner can do this.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .RequireAuthorization("Organizer");

        group.MapDelete("/{speakerId:guid}", DeleteSpeaker)
            .WithName("DeleteSpeaker")
            .WithSummary("Delete (soft) a speaker who has no sessions. Only the conference owner can do this.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .RequireAuthorization("Organizer");
    }

    private static async Task<IResult> GetSpeakers(
        [FromRoute] Guid conferenceId,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetSpeakersQuery(conferenceId), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemDetails();
    }

    private static async Task<IResult> CreateSpeaker(
        [FromRoute] Guid conferenceId,
        [FromBody] CreateSpeakerRequest request,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var command = new CreateSpeakerCommand(conferenceId, request.FirstName, request.LastName, request.Bio);
        var result = await sender.Send(command, cancellationToken);
        return result.IsSuccess
            ? TypedResults.Created($"/api/conferences/{conferenceId}/speakers/{result.Value!.Id}", result.Value)
            : result.ToProblemDetails();
    }

    private static async Task<IResult> UpdateSpeaker(
        [FromRoute] Guid conferenceId,
        [FromRoute] Guid speakerId,
        [FromBody] UpdateSpeakerRequest request,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var command = new UpdateSpeakerCommand(conferenceId, speakerId, request.FirstName, request.LastName, request.Bio);
        var result = await sender.Send(command, cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemDetails();
    }

    private static async Task<IResult> DeleteSpeaker(
        [FromRoute] Guid conferenceId,
        [FromRoute] Guid speakerId,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteSpeakerCommand(conferenceId, speakerId), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemDetails();
    }
}
