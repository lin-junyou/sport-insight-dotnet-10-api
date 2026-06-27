namespace SportInsight.Core.Entities;

public class Tag
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Language { get; set; } = "en";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<ArticleTag> ArticleTags { get; set; } = new List<ArticleTag>();
}
