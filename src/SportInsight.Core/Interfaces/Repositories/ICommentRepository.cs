using SportInsight.Core.DTOs.Comments;
using SportInsight.Core.DTOs.Common;
using SportInsight.Core.Entities;
using SportInsight.Core.Enums;

namespace SportInsight.Core.Interfaces.Repositories;

public interface ICommentRepository : IRepository<Comment>
{
    Task<IReadOnlyList<CommentDto>> GetForArticleAsync(
        Guid articleId,
        CancellationToken cancellationToken = default
    );
    Task<PagedResult<AdminCommentDto>> GetPagedForModerationAsync(
        int page,
        int pageSize,
        CommentStatus? status,
        CancellationToken cancellationToken = default
    );
}
