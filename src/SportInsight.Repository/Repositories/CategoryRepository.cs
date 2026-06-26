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
        CancellationToken cancellationToken = default
    ) =>
        await Set.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.Slug, c.Description, c.Articles.Count))
            .ToListAsync(cancellationToken);

    public async Task<Category?> GetBySlugAsync(
        string slug,
        CancellationToken cancellationToken = default
    ) => await Set.FirstOrDefaultAsync(c => c.Slug == slug, cancellationToken);

    public async Task<bool> SlugExistsAsync(
        string slug,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default
    ) =>
        await Set.AnyAsync(
            c => c.Slug == slug && (excludeId == null || c.Id != excludeId),
            cancellationToken
        );

    public async Task<bool> HasArticlesAsync(
        Guid categoryId,
        CancellationToken cancellationToken = default
    ) => await Db.Articles.AnyAsync(a => a.CategoryId == categoryId, cancellationToken);
}
