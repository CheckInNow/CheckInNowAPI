using Api.Extensions;
using Application.Abstractions.Identity;
using Application.Features.Identity.ConfirmEmail;
using Application.Features.Identity.Login;
using Application.Features.Identity.Login.GoogleLogin;
using Application.Features.Identity.Logout;
using Application.Features.Identity.RefreshToken;
using Application.Features.Identity.Register;
using Application.Features.Identity.ResendVerification;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Api.Endpoints;

public static class IdentityEndpoints
{
    public static void MapIdentityEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/identity")
            .WithTags("Identity");

        group.MapPost("/register", Register)
            .WithName("Register")
            .WithSummary("Register a new user");

        group.MapPost("/login", Login)
            .WithName("Login")
            .WithSummary("Login with email and password");

        group.MapPost("/google", LoginGoogle)
            .WithName("LoginGoogle")
            .WithSummary("Login with Google")
            .WithDescription("`idToken` is the Google ID token (a JWT) that Google Identity Services " +
            "returns to the frontend, e.g. `credential` from the Sign in with Google button or the " +
            "`GoogleLogin` component of @react-oauth/google. An OAuth access token " +
            "(e.g. from `useGoogleLogin` in the default implicit flow) is not accepted. " +
            "The token must be issued for this app's Google client ID. On the first login a new account " +
            "is created; an existing account with a confirmed email is linked to the Google login.")
            .Produces<TokenResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/refresh", Refresh)
            .WithName("RefreshToken")
            .WithSummary("Refresh an expired access token");

        group.MapPost("/logout", Logout)
            .WithName("Logout")
            .WithSummary("Log out: revoke the current user's refresh token")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();

        group.MapPost("/confirm-email", ConfirmEmail)
            .WithName("ConfirmEmail")
            .WithSummary("Confirm email address with the token from the confirmation link")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/resend-verification", ResendVerification)
            .WithName("ResendVerification")
            .WithSummary("Resend the email confirmation link")
            .RequireRateLimiting(RateLimitPolicies.ResendVerification)
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status429TooManyRequests);
    }

    private static async Task<IResult> ConfirmEmail(
        [FromBody] ConfirmEmailCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemDetails();
    }

    private static async Task<IResult> ResendVerification(
        [FromBody] ResendVerificationCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemDetails();
    }

    private static async Task<IResult> Register(
        [FromBody] RegisterCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok() : result.ToProblemDetails();
    }

    private static async Task<IResult> Login(
        [FromBody] LoginCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemDetails();
    }

    private static async Task<IResult> LoginGoogle(
        [FromBody] GoogleLoginCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemDetails();
    }

    private static async Task<IResult> Logout(
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new LogoutCommand(), cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemDetails();
    }

    private static async Task<IResult> Refresh(
        [FromBody] RefreshTokenCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemDetails();
    }
}
