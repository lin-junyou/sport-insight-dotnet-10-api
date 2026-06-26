using SportInsight.Core.Entities;

namespace SportInsight.Service.Auth;

public record AccessToken(string Token, DateTime ExpiresAt);

public interface ITokenService
{
    AccessToken GenerateAccessToken(ApplicationUser user, IEnumerable<string> roles);
    string GenerateRefreshToken();
}
