using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using SportInsight.Core.Common;
using SportInsight.Core.DTOs.Auth;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Core.Interfaces.Services;
using SportInsight.Service.Auth;

namespace SportInsight.Service.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IRefreshTokenRepository _refreshTokens;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITokenService _tokenService;
    private readonly JwtOptions _jwtOptions;
    private readonly ISettingsService _settings;

    public AuthService(
        UserManager<ApplicationUser> userManager,
        IRefreshTokenRepository refreshTokens,
        IUnitOfWork unitOfWork,
        ITokenService tokenService,
        IOptions<JwtOptions> jwtOptions,
        ISettingsService settings
    )
    {
        _userManager = userManager;
        _refreshTokens = refreshTokens;
        _unitOfWork = unitOfWork;
        _tokenService = tokenService;
        _jwtOptions = jwtOptions.Value;
        _settings = settings;
    }

    public async Task<Result<AuthResponse>> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default
    )
    {
        if (!await _settings.IsRegistrationOpenAsync(cancellationToken))
            return Result<AuthResponse>.Forbidden("目前未開放註冊。");

        var existing = await _userManager.FindByEmailAsync(request.Email);
        if (existing is not null)
            return Result<AuthResponse>.Conflict("An account with this email already exists.");

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = request.Email,
            Email = request.Email,
            DisplayName = string.IsNullOrWhiteSpace(request.DisplayName)
                ? request.Email
                : request.DisplayName,
        };

        var result = await _userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded)
            return Result<AuthResponse>.Validation(
                string.Join(" ", result.Errors.Select(e => e.Description))
            );

        await _userManager.AddToRoleAsync(user, RoleNames.Reader);

        var response = await BuildAuthResponseAsync(user, cancellationToken);
        return Result<AuthResponse>.Success(response);
    }

    public async Task<Result<AuthResponse>> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
            return Result<AuthResponse>.Failure(
                ErrorType.Unauthorized,
                "Invalid email or password."
            );

        if (await _userManager.IsLockedOutAsync(user))
            return Result<AuthResponse>.Forbidden("帳號暫時鎖定，請稍後再試。");

        if (!await _userManager.CheckPasswordAsync(user, request.Password))
        {
            await _userManager.AccessFailedAsync(user);
            return Result<AuthResponse>.Failure(
                ErrorType.Unauthorized,
                "Invalid email or password."
            );
        }

        await _userManager.ResetAccessFailedCountAsync(user);
        var response = await BuildAuthResponseAsync(user, cancellationToken);
        return Result<AuthResponse>.Success(response);
    }

    public async Task<Result<AuthResponse>> RefreshAsync(
        RefreshRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var stored = await _refreshTokens.GetByTokenAsync(request.RefreshToken, cancellationToken);
        if (stored is null || !stored.IsActive)
            return Result<AuthResponse>.Failure(
                ErrorType.Unauthorized,
                "Invalid or expired refresh token."
            );

        stored.RevokedAt = DateTime.UtcNow;
        _refreshTokens.Update(stored);

        var response = await BuildAuthResponseAsync(stored.User, cancellationToken);
        return Result<AuthResponse>.Success(response);
    }

    public async Task<Result<UserDto>> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default
    )
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return Result<UserDto>.NotFound("User not found.");

        var roles = await _userManager.GetRolesAsync(user);
        return Result<UserDto>.Success(ToDto(user, roles));
    }

    private async Task<AuthResponse> BuildAuthResponseAsync(
        ApplicationUser user,
        CancellationToken cancellationToken
    )
    {
        var roles = await _userManager.GetRolesAsync(user);
        var access = _tokenService.GenerateAccessToken(user, roles);
        var refresh = _tokenService.GenerateRefreshToken();

        await _refreshTokens.AddAsync(
            new RefreshToken
            {
                Id = Guid.NewGuid(),
                Token = refresh,
                UserId = user.Id,
                ExpiresAt = DateTime.UtcNow.AddDays(_jwtOptions.RefreshTokenDays),
            },
            cancellationToken
        );

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthResponse(access.Token, refresh, access.ExpiresAt, ToDto(user, roles));
    }

    private static UserDto ToDto(ApplicationUser user, IEnumerable<string> roles) =>
        new(
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            user.AvatarUrl,
            user.Bio,
            roles.ToList()
        );
}
