using SportInsight.Core.DTOs.Tags;
using SportInsight.Core.Entities;

namespace SportInsight.Core.Interfaces.Repositories;

public interface ITagRepository : IRepository<Tag>
{
    Task<IReadOnlyList<TagListItemDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<TagListItemDto>> GetPopularAsync(
        int take,
        CancellationToken cancellationToken = default
    );
    Task<Tag?> GetBySlugAsync(string slug, CancellationToken cancellationToken = default);
    Task<bool> SlugExistsAsync(
        string slug,
        Guid? excludeId = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>Resolves existing tags by name and creates any missing ones; returns the full set.</summary>
    Task<IReadOnlyList<Tag>> GetOrCreateByNamesAsync(
        IEnumerable<string> names,
        CancellationToken cancellationToken = default
    );
}
