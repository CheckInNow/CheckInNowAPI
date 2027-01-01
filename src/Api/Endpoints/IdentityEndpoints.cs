using Api.Extensions;
using Application.Abstractions.Identity;
using Application.Features.Identity.ChangePassword;
using Application.Features.Identity.ConfirmEmail;
using Application.Features.Identity.ForgotPassword;
using Application.Features.Identity.GetCurrentUser;
using Application.Features.Identity.Login;
using Application.Features.Identity.Login.GoogleLogin;
using Application.Features.Identity.Logout;
using Application.Features.Identity.RefreshToken;
using Application.Features.Identity.Register;
using Application.Features.Identity.ResendVerification;
using Application.Features.Identity.ResetPassword;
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

        group.MapGet("/me", GetCurrentUser)
            .WithName("GetCurrentUser")
            .WithSummary("Get the profile of the current user. hasPassword is false for accounts created with Google that have not set a password.")
            .Produces<CurrentUserResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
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

        group.MapPost("/forgot-password", ForgotPassword)
            .WithName("ForgotPassword")
            .WithSummary("Send a password reset link; always returns 204, whether or not the account exists")
            .RequireRateLimiting(RateLimitPolicies.ForgotPassword)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status429TooManyRequests);

        group.MapPost("/reset-password", ResetPassword)
            .WithName("ResetPassword")
            .WithSummary("Set a new password with the token from the password reset link")
            .RequireRateLimiting(RateLimitPolicies.ResetPassword)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status429TooManyRequests);

        group.MapPost("/change-password", ChangePassword)
            .WithName("ChangePassword")
            .WithSummary("Change the current user's password. Accounts without a password set it through forgot password. " +
            "Returns new tokens; the previous refresh token stops working.")
            .RequireRateLimiting(RateLimitPolicies.ChangePassword)
            .Produces<TokenResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status429TooManyRequests)
            .RequireAuthorization();
    }

    private static async Task<IResult> ForgotPassword(
        [FromBody] ForgotPasswordCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemDetails();
    }

    private static async Task<IResult> ResetPassword(
        [FromBody] ResetPasswordCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.ToProblemDetails();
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

    private static async Task<IResult> GetCurrentUser(
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetCurrentUserQuery(), cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemDetails();
    }

    private static async Task<IResult> Refresh(
        [FromBody] RefreshTokenCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemDetails();
    }

    private static async Task<IResult> ChangePassword(
        [FromBody] ChangePasswordCommand command,
        [FromServices] ISender sender,
        CancellationToken cancellationToken)
    {
        var result = await sender.Send(command, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.ToProblemDetails();
    }
}
