using SportInsight.Core.Common;
using SportInsight.Core.DTOs.Comments;
using SportInsight.Core.DTOs.Common;
using SportInsight.Core.Enums;

namespace SportInsight.Core.Interfaces.Services;

public interface ICommentService
{
    Task<IReadOnlyList<CommentDto>> GetForArticleAsync(
        Guid articleId,
        CancellationToken cancellationToken = default
    );
    Task<Result<CommentDto>> CreateAsync(
        Guid articleId,
        CreateCommentRequest request,
        Guid userId,
        CancellationToken cancellationToken = default
    );
    Task<Result<CommentDto>> CreateGuestAsync(
        Guid articleId,
        GuestCommentRequest request,
        string? remoteIp,
        CancellationToken cancellationToken = default
    );
    Task<PagedResult<AdminCommentDto>> GetForModerationAsync(
        int page,
        int pageSize,
        CommentStatus? status,
        CancellationToken cancellationToken = default
    );
    Task<Result> SetStatusAsync(
        Guid id,
        CommentStatus status,
        CancellationToken cancellationToken = default
    );
    Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
