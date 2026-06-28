using Microsoft.EntityFrameworkCore;
using SportInsight.Core.DTOs.Articles;
using SportInsight.Core.DTOs.Common;
using SportInsight.Core.Entities;
using SportInsight.Core.Enums;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Repository.Data;

namespace SportInsight.Repository.Repositories;

public class ArticleRepository : Repository<Article>, IArticleRepository
{
    public ArticleRepository(AppDbContext db)
        : base(db) { }

    public async Task<ArticleStatus?> GetStatusAsync(
        Guid id,
        CancellationToken cancellationToken = default
    ) =>
        await Set.Where(a => a.Id == id)
            .Select(a => (ArticleStatus?)a.Status)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<Article?> GetWithTagsAsync(
        Guid id,
        CancellationToken cancellationToken = default
    ) =>
        await Set.Include(a => a.ArticleTags)
                .ThenInclude(at => at.Tag)
            .FirstOrDefaultAsync(a => a.Id == id, cancellationToken);

    public async Task<bool> SlugExistsAsync(
        string slug,
        string language,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default
    ) =>
        await Set.AnyAsync(
            a =>
                a.Slug == slug
                && a.Language == language
                && (excludeId == null || a.Id != excludeId),
            cancellationToken
        );

    public async Task IncrementViewCountAsync(
        Guid id,
        CancellationToken cancellationToken = default
    ) =>
        await Set.Where(a => a.Id == id)
            .ExecuteUpdateAsync(
                s => s.SetProperty(a => a.ViewCount, a => a.ViewCount + 1),
                cancellationToken
            );

    public async Task<PagedResult<ArticleListItemDto>> GetPagedAsync(
        ArticleQuery q,
        Guid? currentUserId,
        CancellationToken cancellationToken = default
    )
    {
        var query = Set.AsNoTracking().AsQueryable();

        if (q.Status.HasValue)
            query = query.Where(a => a.Status == q.Status.Value);

        if (!string.IsNullOrWhiteSpace(q.CategorySlug))
            query = query.Where(a => a.Category.Slug == q.CategorySlug);

        if (!string.IsNullOrWhiteSpace(q.TagSlug))
            query = query.Where(a => a.ArticleTags.Any(at => at.Tag.Slug == q.TagSlug));

        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = $"%{q.Search.Trim()}%";
            query = query.Where(a =>
                EF.Functions.ILike(a.Title, term)
                || EF.Functions.ILike(a.Summary, term)
                || EF.Functions.ILike(a.ContentMarkdown, term)
            );
        }

        if (!string.IsNullOrWhiteSpace(q.Language))
            query = query.Where(a => a.Language == q.Language);

        query = q.Sort switch
        {
            ArticleSort.Updated => query.OrderByDescending(a => a.UpdatedAt),
            ArticleSort.MostCommented => query.OrderByDescending(a =>
                a.Comments.Count(c => c.Status == CommentStatus.Approved)
            ),
            ArticleSort.MostViewed => query.OrderByDescending(a => a.ViewCount),
            _ => query.OrderByDescending(a => a.PublishedAt ?? a.CreatedAt),
        };

        var total = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)
            .Select(a => new ArticleListItemDto(
                a.Id,
                a.Title,
                a.Slug,
                a.Summary,
                a.CoverImageUrl,
                a.Status,
                a.Category.Name,
                a.Category.Slug,
                a.Author.DisplayName,
                a.ViewCount,
                a.Likes.Count + a.AnonymousLikeRows.Count,
                a.Comments.Count(c => c.Status == CommentStatus.Approved),
                a.ArticleTags.Select(at => new TagDto(at.Tag.Id, at.Tag.Name, at.Tag.Slug))
                    .ToList(),
                a.PublishedAt,
                a.CreatedAt,
                a.UpdatedAt,
                a.Language,
                a.IsFeatured
            ))
            .ToListAsync(cancellationToken);

        return new PagedResult<ArticleListItemDto>(items, q.Page, q.PageSize, total);
    }

    public async Task<IReadOnlyList<ArticleListItemDto>> GetFeaturedAsync(
        string? language,
        int take,
        CancellationToken cancellationToken = default
    )
    {
        var query = Set.AsNoTracking()
            .Where(a => a.IsFeatured && a.Status == ArticleStatus.Published);

        if (!string.IsNullOrWhiteSpace(language))
            query = query.Where(a => a.Language == language);

        return await query
            .OrderByDescending(a => a.PublishedAt ?? a.CreatedAt)
            .Take(take)
            .Select(a => new ArticleListItemDto(
                a.Id,
                a.Title,
                a.Slug,
                a.Summary,
                a.CoverImageUrl,
                a.Status,
                a.Category.Name,
                a.Category.Slug,
                a.Author.DisplayName,
                a.ViewCount,
                a.Likes.Count + a.AnonymousLikeRows.Count,
                a.Comments.Count(c => c.Status == CommentStatus.Approved),
                a.ArticleTags.Select(at => new TagDto(at.Tag.Id, at.Tag.Name, at.Tag.Slug))
                    .ToList(),
                a.PublishedAt,
                a.CreatedAt,
                a.UpdatedAt,
                a.Language,
                a.IsFeatured
            ))
            .ToListAsync(cancellationToken);
    }

    public async Task<ArticleDetailDto?> GetDetailBySlugAsync(
        string slug,
        Guid? currentUserId,
        CancellationToken cancellationToken = default,
        bool publishedSiblingsOnly = true
    )
    {
        var uid = currentUserId ?? Guid.Empty;

        return await Set.AsNoTracking()
            .Where(a => a.Slug == slug)
            .Select(a => new ArticleDetailDto(
                a.Id,
                a.Title,
                a.Slug,
                a.Summary,
                a.ContentMarkdown,
                a.CoverImageUrl,
                a.Status,
                a.CategoryId,
                a.Category.Name,
                a.Category.Slug,
                a.AuthorId,
                a.Author.DisplayName,
                a.Author.AvatarUrl,
                a.ViewCount,
                a.Likes.Count + a.AnonymousLikeRows.Count,
                a.Comments.Count(c => c.Status == CommentStatus.Approved),
                currentUserId != null && a.Likes.Any(l => l.UserId == uid),
                a.ArticleTags.Select(at => new TagDto(at.Tag.Id, at.Tag.Name, at.Tag.Slug))
                    .ToList(),
                a.PublishedAt,
                a.CreatedAt,
                a.UpdatedAt,
                a.Language,
                a.TranslationGroupId,
                Db.Articles.Where(x =>
                        x.TranslationGroupId != null
                        && x.TranslationGroupId == a.TranslationGroupId
                        && x.Id != a.Id
                        && (!publishedSiblingsOnly || x.Status == ArticleStatus.Published)
                    )
                    .Select(x => new ArticleTranslationDto(x.Language, x.Slug, x.Title))
                    .ToList(),
                a.IsFeatured
            ))
            .FirstOrDefaultAsync(cancellationToken);
    }
}
