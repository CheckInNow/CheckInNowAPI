using Application.UnitTests.Features.Identity;
using Domain.Constants;
using Domain.Entities;
using FluentAssertions;
using Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace Application.UnitTests.Infrastructure.Identity;

public sealed class IdentityInitializerTests
{
    private const string AdminEmail = "admin@checkinnow.test";
    private const string AdminPassword = "AdminPassword1";

    private readonly UserManager<ApplicationUser> _userManager = IdentityTestHelpers.CreateUserManager();
    private readonly RoleManager<IdentityRole<Guid>> _roleManager = Substitute.For<RoleManager<IdentityRole<Guid>>>(
        Substitute.For<IRoleStore<IdentityRole<Guid>>>(), null, null, null, null);

    public IdentityInitializerTests()
    {
        _userManager.CreateAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>()).Returns(IdentityResult.Success);
        _userManager.AddToRolesAsync(Arg.Any<ApplicationUser>(), Arg.Any<IEnumerable<string>>()).Returns(IdentityResult.Success);
        _roleManager.CreateAsync(Arg.Any<IdentityRole<Guid>>()).Returns(IdentityResult.Success);
    }

    private static IConfiguration Configuration(string? email, string? password) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Admin:Email"] = email,
                ["Admin:Password"] = password
            })
            .Build();

    [Fact]
    public async Task EnsureRolesAsync_Should_Create_Missing_Roles()
    {
        // Arrange
        _roleManager.RoleExistsAsync(Roles.User).Returns(true);

        // Act
        await IdentityInitializer.EnsureRolesAsync(_roleManager, NullLogger.Instance);

        // Assert
        await _roleManager.Received(1).CreateAsync(Arg.Is<IdentityRole<Guid>>(r => r.Name == Roles.Admin));
        await _roleManager.Received(1).CreateAsync(Arg.Is<IdentityRole<Guid>>(r => r.Name == Roles.Organizer));
        await _roleManager.DidNotReceive().CreateAsync(Arg.Is<IdentityRole<Guid>>(r => r.Name == Roles.User));
    }

    [Fact]
    public async Task EnsureAdminAsync_Should_Create_Admin_When_Missing()
    {
        // Act
        await IdentityInitializer.EnsureAdminAsync(_userManager, Configuration(AdminEmail, AdminPassword), NullLogger.Instance);

        // Assert
        await _userManager.Received(1).CreateAsync(
            Arg.Is<ApplicationUser>(u => u.Email == AdminEmail && u.EmailConfirmed),
            AdminPassword);
        await _userManager.Received(1).AddToRolesAsync(
            Arg.Any<ApplicationUser>(),
            Arg.Is<IEnumerable<string>>(roles => roles.Contains(Roles.Admin)));
    }

    [Fact]
    public async Task EnsureAdminAsync_Should_Not_Change_Existing_Admin()
    {
        // Arrange
        var existing = new ApplicationUser { Id = Guid.NewGuid(), Email = AdminEmail };
        _userManager.FindByEmailAsync(AdminEmail).Returns(existing);
        _userManager.IsInRoleAsync(existing, Roles.Admin).Returns(true);

        // Act
        await IdentityInitializer.EnsureAdminAsync(_userManager, Configuration(AdminEmail, AdminPassword), NullLogger.Instance);

        // Assert
        await _userManager.DidNotReceive().CreateAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>());
        await _userManager.DidNotReceive().AddToRolesAsync(Arg.Any<ApplicationUser>(), Arg.Any<IEnumerable<string>>());
    }

    [Theory]
    [InlineData(null, AdminPassword)]
    [InlineData(AdminEmail, null)]
    [InlineData(null, null)]
    public async Task EnsureAdminAsync_Should_Do_Nothing_When_Not_Configured(string? email, string? password)
    {
        // Act
        await IdentityInitializer.EnsureAdminAsync(_userManager, Configuration(email, password), NullLogger.Instance);

        // Assert
        await _userManager.DidNotReceive().FindByEmailAsync(Arg.Any<string>());
        await _userManager.DidNotReceive().CreateAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>());
    }

    [Fact]
    public async Task EnsureAdminAsync_Should_Throw_When_Admin_Cannot_Be_Created()
    {
        // Arrange
        _userManager.CreateAsync(Arg.Any<ApplicationUser>(), Arg.Any<string>())
            .Returns(IdentityResult.Failed(new IdentityError { Description = "Password too weak." }));

        // Act
        var act = () => IdentityInitializer.EnsureAdminAsync(_userManager, Configuration(AdminEmail, "weak"), NullLogger.Instance);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
    }
}
