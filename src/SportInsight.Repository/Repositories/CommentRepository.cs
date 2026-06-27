using Microsoft.EntityFrameworkCore;
using SportInsight.Core.DTOs.Comments;
using SportInsight.Core.DTOs.Common;
using SportInsight.Core.Entities;
using SportInsight.Core.Enums;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Repository.Data;

namespace SportInsight.Repository.Repositories;

public class CommentRepository : Repository<Comment>, ICommentRepository
{
    public CommentRepository(AppDbContext db)
        : base(db) { }

    public async Task<IReadOnlyList<CommentDto>> GetForArticleAsync(
        Guid articleId,
        CancellationToken cancellationToken = default
    )
    {
        var flat = await Set.AsNoTracking()
            .Where(c => c.ArticleId == articleId && c.Status == CommentStatus.Approved)
            .OrderBy(c => c.CreatedAt)
            .Select(c => new
            {
                c.Id,
                c.Content,
                c.Status,
                c.ArticleId,
                c.UserId,
                UserName = c.User != null ? c.User.DisplayName : (c.GuestName ?? "訪客"),
                UserAvatarUrl = c.User != null ? c.User.AvatarUrl : null,
                c.ParentCommentId,
                c.CreatedAt,
            })
            .ToListAsync(cancellationToken);

        var byParent = flat.ToLookup(c => c.ParentCommentId);

        List<CommentDto> Build(Guid? parentId) =>
            byParent[parentId]
                .Select(c => new CommentDto(
                    c.Id,
                    c.Content,
                    c.Status,
                    c.ArticleId,
                    c.UserId,
                    c.UserName,
                    c.UserAvatarUrl,
                    c.ParentCommentId,
                    c.CreatedAt,
                    Build(c.Id)
                ))
                .ToList();

        return Build(null);
    }

    public async Task<PagedResult<AdminCommentDto>> GetPagedForModerationAsync(
        int page,
        int pageSize,
        CommentStatus? status,
        CancellationToken cancellationToken = default
    )
    {
        var query = Set.AsNoTracking().AsQueryable();
        if (status.HasValue)
            query = query.Where(c => c.Status == status.Value);

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new AdminCommentDto(
                c.Id,
                c.Content,
                c.Status,
                c.ArticleId,
                c.Article.Title,
                c.User != null ? c.User.DisplayName : (c.GuestName ?? "訪客"),
                c.CreatedAt
            ))
            .ToListAsync(cancellationToken);

        return new PagedResult<AdminCommentDto>(items, page, pageSize, total);
    }
}
