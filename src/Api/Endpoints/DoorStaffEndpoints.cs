using Api.Extensions;
using Api.Requests.DoorStaff;
using Application.Features.DoorStaff.Add;
using Application.Features.DoorStaff.Delete;
using Application.Features.DoorStaff.Get;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Endpoints;

public static class DoorStaffEndpoints
{
    public static void MapDoorStaffEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/conferences/{conferenceId:guid}/staff")
            .WithTags("Door staff")
            .RequireAuthorization("Organizer");

        group.MapGet("/", GetDoorStaff)
            .WithName("GetDoorStaff")
            .WithSummary("Get the door staff of a conference. Only the conference owner can do this.")
            .Produces<List<ConferenceDoorStaffResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", AddDoorStaff)
            .WithName("AddDoorStaff")
            .WithSummary("Add an existing user with a confirmed email as door staff. Only the conference owner can do this.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{userId:guid}", DeleteDoorStaff)
            .WithName("DeleteDoorStaff")
            .WithSummary("Remove a user from the door staff. Only the conference owner can do this.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<IResult> GetDoorStaff(
        [FromRoute] Guid conferenceId,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetConferenceDoorStaffQuery(conferenceId), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemDetails();
    }

    private static async Task<IResult> AddDoorStaff(
        [FromRoute] Guid conferenceId,
        [FromBody] AddDoorStaffRequest request,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new AddConferenceDoorStaffCommand(conferenceId, request.Email), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemDetails();
    }

    private static async Task<IResult> DeleteDoorStaff(
        [FromRoute] Guid conferenceId,
        [FromRoute] Guid userId,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new DeleteConferenceDoorStaffCommand(conferenceId, userId), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemDetails();
    }
}
