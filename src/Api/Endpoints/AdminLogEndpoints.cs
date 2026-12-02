using Api.Extensions;
using Application.Abstractions.Logs;
using Application.Features.Logs.Get;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Endpoints;

public static class AdminLogEndpoints
{
    public static void MapAdminLogEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/admin/logs")
            .WithTags("Admin - Logs")
            .RequireAuthorization("Admin")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/", GetLogs)
            .WithName("GetLogs")
            .WithSummary("Get application logs, newest first. Defaults to the last hour.")
            .Produces<IReadOnlyList<LogEntry>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
    }

    private static async Task<IResult> GetLogs(
        [AsParameters] GetLogsQuery query,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(query, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemDetails();
    }
}
