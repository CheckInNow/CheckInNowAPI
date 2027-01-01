using Application.Abstractions.Identity;
using Application.Features.Identity.GetCurrentUser;
using Domain.Common;
using Domain.Constants;
using Domain.Entities;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using NSubstitute;

namespace Application.UnitTests.Features.Identity;

public sealed class GetCurrentUserQueryHandlerTests
{
    private readonly UserManager<ApplicationUser> _userManager = IdentityTestHelpers.CreateUserManager();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly GetCurrentUserQueryHandler _handler;

    private readonly ApplicationUser _user = new()
    {
        Id = Guid.NewGuid(),
        Email = "anna@example.com",
        FirstName = "Anna",
        LastName = "Nowak",
        EmailConfirmed = true,
        PasswordHash = "hash"
    };

    public GetCurrentUserQueryHandlerTests()
    {
        _handler = new GetCurrentUserQueryHandler(_userManager, _currentUser);

        _currentUser.UserId.Returns(_user.Id);
        _userManager.FindByIdAsync(_user.Id.ToString()).Returns(_user);
        _userManager.GetRolesAsync(_user).Returns(new List<string> { Roles.User, Roles.Organizer } as IList<string>);
    }

    [Fact]
    public async Task Handle_Should_Return_Profile_Of_Current_User()
    {
        // Act
        var result = await _handler.Handle(new GetCurrentUserQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.Id.Should().Be(_user.Id);
        result.Value.Email.Should().Be("anna@example.com");
        result.Value.FirstName.Should().Be("Anna");
        result.Value.LastName.Should().Be("Nowak");
        result.Value.Roles.Should().Equal(Roles.Organizer, Roles.User);
        result.Value.EmailConfirmed.Should().BeTrue();
        result.Value.HasPassword.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_Should_Return_HasPassword_False_For_Account_Without_Password()
    {
        // Arrange
        _user.PasswordHash = null;

        // Act
        var result = await _handler.Handle(new GetCurrentUserQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value!.HasPassword.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_Should_Return_Forbidden_When_Current_User_Is_Unknown()
    {
        // Arrange
        _currentUser.UserId.Returns((Guid?)null);

        // Act
        var result = await _handler.Handle(new GetCurrentUserQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.Forbidden);
        result.Error.Code.Should().Be("Auth.Forbidden");
    }

    [Fact]
    public async Task Handle_Should_Return_NotFound_When_User_Does_Not_Exist()
    {
        // Arrange
        _userManager.FindByIdAsync(_user.Id.ToString()).Returns((ApplicationUser?)null);

        // Act
        var result = await _handler.Handle(new GetCurrentUserQuery(), TestContext.Current.CancellationToken);

        // Assert
        result.IsFailure.Should().BeTrue();
        result.Error!.Type.Should().Be(ErrorType.NotFound);
        result.Error.Code.Should().Be("User.NotFound");
    }
}
