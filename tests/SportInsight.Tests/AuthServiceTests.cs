using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Moq;
using SportInsight.Core.Common;
using SportInsight.Core.DTOs.Auth;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Core.Interfaces.Services;
using SportInsight.Service.Auth;
using SportInsight.Service.Services;
using Xunit;

namespace SportInsight.Tests;

public class AuthServiceTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManager;
    private readonly Mock<IRefreshTokenRepository> _refreshTokens = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly Mock<ISettingsService> _settings = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        _userManager = new Mock<UserManager<ApplicationUser>>(
            store.Object,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null
        );

        _sut = new AuthService(
            _userManager.Object,
            _refreshTokens.Object,
            _uow.Object,
            _tokenService.Object,
            Options.Create(new JwtOptions()),
            _settings.Object
        );
    }

    [Fact]
    public async Task RegisterAsync_returns_forbidden_when_registration_is_closed()
    {
        _settings
            .Setup(s => s.IsRegistrationOpenAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _sut.RegisterAsync(
            new RegisterRequest("test@example.com", "Password123!", "TestUser")
        );

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
        // No user lookup or creation should happen
        _userManager.Verify(m => m.FindByEmailAsync(It.IsAny<string>()), Times.Never);
        _userManager.Verify(
            m => m.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()),
            Times.Never
        );
    }

    [Fact]
    public async Task LoginAsync_returns_unauthorized_when_user_not_found()
    {
        _userManager
            .Setup(m => m.FindByEmailAsync("nobody@example.com"))
            .ReturnsAsync((ApplicationUser?)null);

        var result = await _sut.LoginAsync(new LoginRequest("nobody@example.com", "pass"));

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorType.Unauthorized, result.ErrorType);
    }

    [Fact]
    public async Task LoginAsync_returns_forbidden_when_account_is_locked_out()
    {
        var user = new ApplicationUser { Id = Guid.NewGuid(), Email = "user@example.com" };
        _userManager.Setup(m => m.FindByEmailAsync(user.Email)).ReturnsAsync(user);
        _userManager.Setup(m => m.IsLockedOutAsync(user)).ReturnsAsync(true);

        var result = await _sut.LoginAsync(new LoginRequest(user.Email!, "wrong"));

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
        _userManager.Verify(
            m => m.CheckPasswordAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()),
            Times.Never
        );
    }

    [Fact]
    public async Task LoginAsync_increments_access_failed_count_on_wrong_password()
    {
        var user = new ApplicationUser { Id = Guid.NewGuid(), Email = "user@example.com" };
        _userManager.Setup(m => m.FindByEmailAsync(user.Email)).ReturnsAsync(user);
        _userManager.Setup(m => m.IsLockedOutAsync(user)).ReturnsAsync(false);
        _userManager.Setup(m => m.CheckPasswordAsync(user, "wrong")).ReturnsAsync(false);
        _userManager.Setup(m => m.AccessFailedAsync(user)).ReturnsAsync(IdentityResult.Success);

        var result = await _sut.LoginAsync(new LoginRequest(user.Email!, "wrong"));

        Assert.False(result.Succeeded);
        Assert.Equal(ErrorType.Unauthorized, result.ErrorType);
        _userManager.Verify(m => m.AccessFailedAsync(user), Times.Once);
    }
}
