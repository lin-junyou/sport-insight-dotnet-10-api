namespace SportInsight.Core.DTOs.Dashboard;

public record DashboardStatsDto(
    int TotalArticles,
    int PublishedArticles,
    int DraftArticles,
    int TotalCategories,
    int TotalTags,
    int TotalComments,
    int PendingComments,
    int TotalUsers,
    int TotalViews,
    IReadOnlyList<RecentArticleDto> RecentArticles,
    IReadOnlyList<RecentCommentDto> RecentComments
);

public record RecentArticleDto(
    Guid Id,
    string Title,
    string Slug,
    int ViewCount,
    DateTime CreatedAt
);

public record RecentCommentDto(
    Guid Id,
    string Content,
    string UserName,
    string ArticleTitle,
    DateTime CreatedAt
);
