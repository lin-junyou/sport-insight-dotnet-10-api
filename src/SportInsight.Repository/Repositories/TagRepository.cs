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
        string? language = null,
        CancellationToken cancellationToken = default
    )
    {
        var query = Set.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(language))
            query = query.Where(t => t.Language == language);
        return await query
            .OrderBy(t => t.Name)
            .Select(t => new TagListItemDto(t.Id, t.Name, t.Slug, t.ArticleTags.Count, t.Language))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TagListItemDto>> GetPopularAsync(
        int take,
        string? language = null,
        CancellationToken cancellationToken = default
    )
    {
        var query = Set.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(language))
            query = query.Where(t => t.Language == language);
        return await query
            .OrderByDescending(t => t.ArticleTags.Count)
            .ThenBy(t => t.Name)
            .Take(take)
            .Select(t => new TagListItemDto(t.Id, t.Name, t.Slug, t.ArticleTags.Count, t.Language))
            .ToListAsync(cancellationToken);
    }

    public async Task<Tag?> GetBySlugAsync(
        string slug,
        CancellationToken cancellationToken = default
    ) => await Set.FirstOrDefaultAsync(t => t.Slug == slug, cancellationToken);

    public async Task<bool> SlugExistsAsync(
        string slug,
        string language,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default
    ) =>
        await Set.AnyAsync(
            t =>
                t.Slug == slug
                && t.Language == language
                && (excludeId == null || t.Id != excludeId),
            cancellationToken
        );

    public async Task<IReadOnlyList<Tag>> GetOrCreateByNamesAsync(
        IEnumerable<string> names,
        string language,
        CancellationToken cancellationToken = default
    )
    {
        // De-dupe the incoming names case-insensitively (keep first spelling).
        var cleaned = names
            .Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(n => n.Trim())
            .GroupBy(n => n.ToLowerInvariant())
            .Select(g => g.First())
            .ToList();

        if (cleaned.Count == 0)
            return Array.Empty<Tag>();

        // Match existing tags by NAME (case-insensitive, per language) rather than by
        // generated slug — a hand-picked slug must not spawn a duplicate of the same name.
        var lowered = cleaned.Select(n => n.ToLowerInvariant()).ToList();
        var existing = await Set.Where(t =>
                t.Language == language && lowered.Contains(t.Name.ToLower())
            )
            .ToListAsync(cancellationToken);
        var existingNames = existing.Select(t => t.Name.ToLowerInvariant()).ToHashSet();

        var toCreate = cleaned
            .Where(name => !existingNames.Contains(name.ToLowerInvariant()))
            .Select(name => new Tag
            {
                Id = Guid.NewGuid(),
                Name = name,
                Slug = Slug.Generate(name),
                Language = language,
            })
            .ToList();

        if (toCreate.Count > 0)
            await Set.AddRangeAsync(toCreate, cancellationToken);

        return existing.Concat(toCreate).ToList();
    }
}
