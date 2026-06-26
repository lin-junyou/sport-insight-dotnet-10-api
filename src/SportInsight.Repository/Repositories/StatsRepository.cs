using Microsoft.EntityFrameworkCore;
using SportInsight.Core.DTOs.Dashboard;
using SportInsight.Core.Enums;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Repository.Data;

namespace SportInsight.Repository.Repositories;

public class StatsRepository : IStatsRepository
{
    private readonly AppDbContext _db;

    public StatsRepository(AppDbContext db) => _db = db;

    public async Task<DashboardStatsDto> GetStatsAsync(
        CancellationToken cancellationToken = default
    )
    {
        var totalArticles = await _db.Articles.CountAsync(cancellationToken);
        var published = await _db.Articles.CountAsync(
            a => a.Status == ArticleStatus.Published,
            cancellationToken
        );
        var drafts = await _db.Articles.CountAsync(
            a => a.Status == ArticleStatus.Draft,
            cancellationToken
        );
        var categories = await _db.Categories.CountAsync(cancellationToken);
        var tags = await _db.Tags.CountAsync(cancellationToken);
        var comments = await _db.Comments.CountAsync(cancellationToken);
        var pendingComments = await _db.Comments.CountAsync(
            c => c.Status == CommentStatus.Pending,
            cancellationToken
        );
        var users = await _db.Users.CountAsync(cancellationToken);
        var totalViews =
            await _db.Articles.SumAsync(a => (int?)a.ViewCount, cancellationToken) ?? 0;

        var recentArticles = await _db
            .Articles.AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .Take(5)
            .Select(a => new RecentArticleDto(a.Id, a.Title, a.Slug, a.ViewCount, a.CreatedAt))
            .ToListAsync(cancellationToken);

        var recentComments = await _db
            .Comments.AsNoTracking()
            .OrderByDescending(c => c.CreatedAt)
            .Take(5)
            .Select(c => new RecentCommentDto(
                c.Id,
                c.Content,
                c.User.DisplayName,
                c.Article.Title,
                c.CreatedAt
            ))
            .ToListAsync(cancellationToken);

        return new DashboardStatsDto(
            totalArticles,
            published,
            drafts,
            categories,
            tags,
            comments,
            pendingComments,
            users,
            totalViews,
            recentArticles,
            recentComments
        );
    }
}
