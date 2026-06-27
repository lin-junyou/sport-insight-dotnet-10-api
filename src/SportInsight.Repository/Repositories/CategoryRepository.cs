using Microsoft.EntityFrameworkCore;
using SportInsight.Core.DTOs.Categories;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Repository.Data;

namespace SportInsight.Repository.Repositories;

public class CategoryRepository : Repository<Category>, ICategoryRepository
{
    public CategoryRepository(AppDbContext db)
        : base(db) { }

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(
        string? language = null,
        CancellationToken cancellationToken = default
    )
    {
        var query = Set.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(language))
            query = query.Where(c => c.Language == language);
        return await query
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(
                c.Id,
                c.Name,
                c.Slug,
                c.Description,
                c.Articles.Count,
                c.Language
            ))
            .ToListAsync(cancellationToken);
    }

    public async Task<Category?> GetBySlugAsync(
        string slug,
        string language,
        CancellationToken cancellationToken = default
    ) =>
        await Set.FirstOrDefaultAsync(
            c => c.Slug == slug && c.Language == language,
            cancellationToken
        );

    public async Task<bool> SlugExistsAsync(
        string slug,
        string language,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default
    ) =>
        await Set.AnyAsync(
            c =>
                c.Slug == slug
                && c.Language == language
                && (excludeId == null || c.Id != excludeId),
            cancellationToken
        );

    public async Task<bool> HasArticlesAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default
    ) => await Db.Articles.AnyAsync(a => a.CategoryId == categoryId, cancellationToken);
}
