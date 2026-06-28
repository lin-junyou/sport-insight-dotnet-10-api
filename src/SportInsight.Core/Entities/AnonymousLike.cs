namespace SportInsight.Core.Entities;

public class AnonymousLike
{
    public Guid Id { get; set; }
    public Guid ArticleId { get; set; }
    public string IpHash { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
