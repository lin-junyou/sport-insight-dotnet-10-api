using SportInsight.Core.Enums;

namespace SportInsight.Core.Entities;

public class Article
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string ContentMarkdown { get; set; } = string.Empty;
    public string? CoverImageUrl { get; set; }
    public ArticleStatus Status { get; set; } = ArticleStatus.Draft;
    public string Language { get; set; } = "en";

    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public Guid AuthorId { get; set; }
    public ApplicationUser Author { get; set; } = null!;

    public int ViewCount { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Shared identifier linking all language versions of the same article.
    /// Null means this article is not part of any translation group.
    /// </summary>
    public Guid? TranslationGroupId { get; set; }

    /// <summary>When true, the article appears in the home page featured carousel.</summary>
    public bool IsFeatured { get; set; }

    public ICollection<ArticleTag> ArticleTags { get; set; } = new List<ArticleTag>();
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    public ICollection<ArticleLike> Likes { get; set; } = new List<ArticleLike>();
    public ICollection<AnonymousLike> AnonymousLikeRows { get; set; } = new List<AnonymousLike>();
}
