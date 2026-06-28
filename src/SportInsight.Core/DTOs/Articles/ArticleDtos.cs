using SportInsight.Core.Enums;

namespace SportInsight.Core.DTOs.Articles;

public record ArticleListItemDto(
    Guid Id,
    string Title,
    string Slug,
    string Summary,
    string? CoverImageUrl,
    ArticleStatus Status,
    string CategoryName,
    string CategorySlug,
    string AuthorName,
    int ViewCount,
    int LikeCount,
    int CommentCount,
    IReadOnlyList<TagDto> Tags,
    DateTime? PublishedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    string Language,
    bool IsFeatured
);

public record ArticleTranslationDto(string Language, string Slug, string Title);

public record ArticleDetailDto(
    Guid Id,
    string Title,
    string Slug,
    string Summary,
    string ContentMarkdown,
    string? CoverImageUrl,
    ArticleStatus Status,
    Guid CategoryId,
    string CategoryName,
    string CategorySlug,
    Guid AuthorId,
    string AuthorName,
    string? AuthorAvatarUrl,
    int ViewCount,
    int LikeCount,
    int CommentCount,
    bool LikedByCurrentUser,
    IReadOnlyList<TagDto> Tags,
    DateTime? PublishedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    string Language,
    Guid? TranslationGroupId,
    IReadOnlyList<ArticleTranslationDto> Translations,
    bool IsFeatured
);

public record TagDto(Guid Id, string Name, string Slug);

public record CreateArticleRequest(
    string Title,
    string Summary,
    string ContentMarkdown,
    string? CoverImageUrl,
    Guid CategoryId,
    IReadOnlyList<string> Tags,
    ArticleStatus Status,
    string Language,
    Guid? TranslationOfArticleId = null,
    bool IsFeatured = false
);

public record UpdateArticleRequest(
    string Title,
    string Summary,
    string ContentMarkdown,
    string? CoverImageUrl,
    Guid CategoryId,
    IReadOnlyList<string> Tags,
    ArticleStatus Status,
    string Language,
    Guid? TranslationOfArticleId = null,
    bool IsFeatured = false
);

public record SetFeaturedRequest(bool IsFeatured);

public enum ArticleSort
{
    Latest = 0,
    Updated = 1,
    MostCommented = 2,
    MostViewed = 3,
}

public class ArticleQuery
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string? CategorySlug { get; set; }
    public string? TagSlug { get; set; }
    public string? Search { get; set; }
    public ArticleSort Sort { get; set; } = ArticleSort.Latest;
    public ArticleStatus? Status { get; set; }
    public string? Language { get; set; }
}
