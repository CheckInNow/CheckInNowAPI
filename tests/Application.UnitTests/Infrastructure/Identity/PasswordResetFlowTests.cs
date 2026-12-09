using Application.Abstractions.Email;
using Application.Abstractions.Identity;
using Application.Abstractions.Shared;
using Application.Features.Identity.ForgotPassword;
using Application.Features.Identity.Login;
using Application.Features.Identity.ResetPassword;
using Domain.Entities;
using FluentAssertions;
using Infrastructure;
using Infrastructure.Identity;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Application.UnitTests.Infrastructure.Identity;

public sealed class PasswordResetFlowTests : IAsyncDisposable
{
    private const string OldPassword = "OldPassword1";
    private const string NewPassword = "NewPassword1";

    private readonly ServiceProvider _provider;
    private readonly AsyncServiceScope _scope;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly CapturingEmailSender _emailSender = new();

    public PasswordResetFlowTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Secret"] = "unit-test-secret-that-is-long-enough-123",
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "test-audience",
                ["Jwt:ExpirationInMinutes"] = "15",
                ["Jwt:RefreshTokenExpirationInDays"] = "7",
                ["Cors:Origin"] = "https://frontend.test"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddLogging();
        var databaseName = Guid.NewGuid().ToString();
        services.AddDbContext<AppDbContext>(o => o.UseInMemoryDatabase(databaseName));
        services.AddInfrastructure(configuration);

        _provider = services.BuildServiceProvider();
        _scope = _provider.CreateAsyncScope();
        _userManager = _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    }

    public async ValueTask DisposeAsync()
    {
        await _scope.DisposeAsync();
        await _provider.DisposeAsync();
    }

    private ForgotPasswordCommandHandler CreateForgotHandler() => new(
        _userManager,
        _scope.ServiceProvider.GetRequiredService<IFrontendLinkBuilder>(),
        _emailSender,
        NullLogger<ForgotPasswordCommandHandler>.Instance);

    private ResetPasswordCommandHandler CreateResetHandler() => new(_userManager);

    private async Task<ApplicationUser> CreateUserAsync(string? password)
    {
        var user = new ApplicationUser
        {
            FirstName = "Jan",
            LastName = "Kowalski",
            Email = "jan+test@example.com",
            UserName = "jan+test@example.com",
            EmailConfirmed = true
        };

        var result = password is null
            ? await _userManager.CreateAsync(user)
            : await _userManager.CreateAsync(user, password);
        result.Succeeded.Should().BeTrue();
        return user;
    }

    // Requests a reset and returns the (userId, token) the frontend would read from the emailed link.
    private async Task<(Guid UserId, string Token)> RequestResetAndReadLinkAsync(string email)
    {
        var result = await CreateForgotHandler().Handle(new ForgotPasswordCommand(email), TestContext.Current.CancellationToken);
        result.IsSuccess.Should().BeTrue();

        var mail = _emailSender.Sent.Should().ContainSingle().Subject;
        mail.Receiver.Should().Be(email);
        var link = mail.Text.Split('\n').Single(line => line.StartsWith("https://frontend.test/reset-password?"));
        var query = QueryHelpers.ParseQuery(new Uri(link).Query);
        return (Guid.Parse(query["userId"].ToString()), query["token"].ToString());
    }

    [Fact]
    public void PasswordReset_Token_Should_Expire_After_1_Hour()
    {
        _provider.GetRequiredService<IOptions<PasswordResetTokenProviderOptions>>().Value.TokenLifespan
            .Should().Be(TimeSpan.FromHours(1));
    }

    [Fact]
    public void AddInfrastructure_Should_Use_Dedicated_Password_Reset_Token_Provider()
    {
        _provider.GetRequiredService<IOptions<IdentityOptions>>().Value.Tokens.PasswordResetTokenProvider
            .Should().Be(PasswordResetTokenProviderOptions.ProviderName);
    }

    [Fact]
    public async Task Reset_Should_Set_New_Password_And_Invalidate_Old_Password_And_Refresh_Token()
    {
        // Arrange: a logged-in user with an active session
        var user = await CreateUserAsync(OldPassword);
        var tokenService = _scope.ServiceProvider.GetRequiredService<ITokenService>();
        var oldSession = await tokenService.GenerateTokenAsync(user, TestContext.Current.CancellationToken);

        // Act: request reset, open the link, set a new password
        var (userId, token) = await RequestResetAndReadLinkAsync(user.Email!);
        var reset = await CreateResetHandler().Handle(
            new ResetPasswordCommand(userId, token, NewPassword), TestContext.Current.CancellationToken);

        // Assert
        reset.IsSuccess.Should().BeTrue();

        var login = new LoginCommandHandler(_userManager, tokenService);
        (await login.Handle(new LoginCommand(user.Email!, NewPassword), TestContext.Current.CancellationToken))
            .IsSuccess.Should().BeTrue();
        (await login.Handle(new LoginCommand(user.Email!, OldPassword), TestContext.Current.CancellationToken))
            .IsFailure.Should().BeTrue();

        var refreshOld = () => tokenService.RefreshTokenAsync(
            oldSession.AccessToken, oldSession.RefreshToken, TestContext.Current.CancellationToken);
        await refreshOld.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Reset_Should_Revoke_Refresh_Token_In_Database()
    {
        // Arrange
        var user = await CreateUserAsync(OldPassword);
        var tokenService = _scope.ServiceProvider.GetRequiredService<ITokenService>();
        var oldSession = await tokenService.GenerateTokenAsync(user, TestContext.Current.CancellationToken);
        var (userId, token) = await RequestResetAndReadLinkAsync(user.Email!);

        // Act
        await CreateResetHandler().Handle(new ResetPasswordCommand(userId, token, NewPassword), TestContext.Current.CancellationToken);

        // Assert: read in a fresh scope so the stored state is checked, not the tracked entity
        await using var verifyScope = _provider.CreateAsyncScope();
        var stored = await verifyScope.ServiceProvider.GetRequiredService<AppDbContext>().Users
            .AsNoTracking().SingleAsync(u => u.Id == user.Id, TestContext.Current.CancellationToken);
        stored.RefreshToken.Should().BeNull();
        stored.RefreshTokenExpiryTime.Should().BeNull();

        var refreshOld = () => verifyScope.ServiceProvider.GetRequiredService<ITokenService>()
            .RefreshTokenAsync(oldSession.AccessToken, oldSession.RefreshToken, TestContext.Current.CancellationToken);
        await refreshOld.Should().ThrowAsync<InvalidOperationException>();
    }

    [Fact]
    public async Task Reset_Token_Should_Not_Be_Usable_Twice()
    {
        // Arrange
        var user = await CreateUserAsync(OldPassword);
        var (userId, token) = await RequestResetAndReadLinkAsync(user.Email!);
        (await CreateResetHandler().Handle(new ResetPasswordCommand(userId, token, NewPassword), TestContext.Current.CancellationToken))
            .IsSuccess.Should().BeTrue();

        // Act
        var second = await CreateResetHandler().Handle(
            new ResetPasswordCommand(userId, token, "AnotherPassword1"), TestContext.Current.CancellationToken);

        // Assert
        second.IsFailure.Should().BeTrue();
        second.Error!.Code.Should().Be("Auth.InvalidResetToken");
        (await _userManager.CheckPasswordAsync(user, NewPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task Reset_Should_Set_First_Password_For_Account_Without_Password()
    {
        // Arrange: e.g. an account created with Google
        var user = await CreateUserAsync(password: null);
        (await _userManager.HasPasswordAsync(user)).Should().BeFalse();
        var (userId, token) = await RequestResetAndReadLinkAsync(user.Email!);

        // Act
        var result = await CreateResetHandler().Handle(
            new ResetPasswordCommand(userId, token, NewPassword), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        (await _userManager.CheckPasswordAsync(user, NewPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task Reset_Should_Reject_Token_From_Another_Purpose()
    {
        // Arrange
        var user = await CreateUserAsync(OldPassword);
        var confirmationToken = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var encoded = WebEncoders.Base64UrlEncode(System.Text.Encoding.UTF8.GetBytes(confirmationToken));

        // Act
        var result = await CreateResetHandler().Handle(
            new ResetPasswordCommand(user.Id, encoded, NewPassword), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Auth.InvalidResetToken");
        (await _userManager.CheckPasswordAsync(user, OldPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task Reset_Should_Fail_For_User_Banned_After_Requesting_Reset_And_Keep_Ban()
    {
        // Arrange
        var user = await CreateUserAsync(OldPassword);
        var (userId, token) = await RequestResetAndReadLinkAsync(user.Email!);
        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.MaxValue;
        await _userManager.UpdateAsync(user);

        // Act
        var result = await CreateResetHandler().Handle(
            new ResetPasswordCommand(userId, token, NewPassword), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Code.Should().Be("Auth.InvalidResetToken");
        (await _userManager.IsLockedOutAsync(user)).Should().BeTrue();
        (await _userManager.CheckPasswordAsync(user, OldPassword)).Should().BeTrue();
    }

    [Fact]
    public async Task Forgot_Should_Not_Send_Email_To_Banned_User()
    {
        // Arrange
        var user = await CreateUserAsync(OldPassword);
        user.LockoutEnabled = true;
        user.LockoutEnd = DateTimeOffset.MaxValue;
        await _userManager.UpdateAsync(user);

        // Act
        var result = await CreateForgotHandler().Handle(new ForgotPasswordCommand(user.Email!), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        _emailSender.Sent.Should().BeEmpty();
    }

    private sealed class CapturingEmailSender : IEmailSender
    {
        public List<(string Receiver, string Subject, string Text, string Html)> Sent { get; } = [];

        public Task SendEmailAsync(string receiver, string subject, string text, string html)
        {
            Sent.Add((receiver, subject, text, html));
            return Task.CompletedTask;
        }
    }
}
