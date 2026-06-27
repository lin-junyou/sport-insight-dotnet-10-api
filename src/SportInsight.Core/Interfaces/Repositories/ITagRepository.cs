using SportInsight.Core.DTOs.Tags;
using SportInsight.Core.Entities;

namespace SportInsight.Core.Interfaces.Repositories;

public interface ITagRepository : IRepository<Tag>
{
    Task<IReadOnlyList<TagListItemDto>> GetAllAsync(
        string? language = null,
        CancellationToken cancellationToken = default
    );
    Task<IReadOnlyList<TagListItemDto>> GetPopularAsync(
        int take,
        string? language = null,
        CancellationToken cancellationToken = default
    );
    Task<Tag?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<bool> SlugExistsAsync(
        string slug,
        string language,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>Resolves existing tags by name (scoped to language) and creates any missing ones; returns the full set.</summary>
    Task<IReadOnlyList<Tag>> GetOrCreateByNamesAsync(
        IEnumerable<string> names,
        string language,
        CancellationToken cancellationToken = default
    );
}
