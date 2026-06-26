using Microsoft.EntityFrameworkCore;
using SportInsight.Core.Common;
using SportInsight.Core.DTOs.Tags;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Repository.Data;

namespace SportInsight.Repository.Repositories;

public class TagRepository : Repository<Tag>, ITagRepository
{
    public TagRepository(AppDbContext db)
        : base(db) { }

    public async Task<IReadOnlyList<TagListItemDto>> GetAllAsync(
        CancellationToken cancellationToken = default
    ) =>
        await Set.AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => new TagListItemDto(t.Id, t.Name, t.Slug, t.ArticleTags.Count))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TagListItemDto>> GetPopularAsync(
        int take,
        CancellationToken cancellationToken = default
    ) =>
        await Set.AsNoTracking()
            .OrderByDescending(t => t.ArticleTags.Count)
            .ThenBy(t => t.Name)
            .Take(take)
            .Select(t => new TagListItemDto(t.Id, t.Name, t.Slug, t.ArticleTags.Count))
            .ToListAsync(cancellationToken);

    public async Task<Tag?> GetBySlugAsync(
        string slug,
        CancellationToken cancellationToken = default
    ) => await Set.FirstOrDefaultAsync(t => t.Slug == slug, cancellationToken);

    public async Task<bool> SlugExistsAsync(
        string slug,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default
    ) =>
        await Set.AnyAsync(
            t => t.Slug == slug && (excludeId == null || t.Id != excludeId),
            cancellationToken
        );

    public async Task<IReadOnlyList<Tag>> GetOrCreateByNamesAsync(
        IEnumerable<string> names,
        CancellationToken cancellationToken = default
    )
    {
        var cleaned = names
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n.Trim())
            .GroupBy(n => Slug.Generate(n))
            .Select(g => (Slug: g.Key, Name: g.First()))
            .ToList();

        if (cleaned.Count == 0)
            return Array.Empty<Tag>();

        var slugs = cleaned.Select(c => c.Slug).ToList();
        var existing = await Set.Where(t => slugs.Contains(t.Slug)).ToListAsync(cancellationToken);
        var existingSlugs = existing.Select(t => t.Slug).ToHashSet();

        var toCreate = cleaned
            .Where(c => !existingSlugs.Contains(c.Slug))
            .Select(c => new Tag
            {
                Id = Guid.NewGuid(),
                Name = c.Name,
                Slug = c.Slug,
            })
            .ToList();

        if (toCreate.Count > 0)
            await Set.AddRangeAsync(toCreate, cancellationToken);

        return existing.Concat(toCreate).ToList();
    }
}
