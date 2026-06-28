using SportInsight.Core.Common;

namespace SportInsight.Core.Interfaces.Services;

public record LikeResult(bool Liked, int LikeCount);

public interface ILikeService
{
    Task<Result<LikeResult>> ToggleAsync(
        Guid articleId,
        Guid userId,
        CancellationToken cancellationToken = default
    );

    Task<Result<LikeResult>> AdjustAnonymousAsync(
        Guid articleId,
        bool liked,
        string clientIp,
        CancellationToken ct = default
    );
}
