using SportInsight.Core.Common;
using SportInsight.Core.DTOs.Articles;
using SportInsight.Core.DTOs.Common;
using SportInsight.Core.Entities;
using SportInsight.Core.Enums;
using SportInsight.Core.Interfaces;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Core.Interfaces.Services;
using SportInsight.Service.Deploy;

namespace SportInsight.Service.Services;

public class ArticleService : IArticleService
{
    private readonly IArticleRepository _articles;
    private readonly ICategoryRepository _categories;
    private readonly ITagRepository _tags;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMediaUrlResolver _urls;
    private readonly DeployHookDebouncer _debouncer;

    public ArticleService(
        IArticleRepository articles,
        ICategoryRepository categories,
        ITagRepository tags,
        IUnitOfWork unitOfWork,
        IMediaUrlResolver urls,
        DeployHookDebouncer debouncer
    )
    {
        _articles = articles;
        _categories = categories;
        _tags = tags;
        _unitOfWork = unitOfWork;
        _urls = urls;
        _debouncer = debouncer;
    }

    public async Task<PagedResult<ArticleListItemDto>> GetPagedAsync(
        ArticleQuery query,
        CancellationToken cancellationToken = default
    )
    {
        query.Page = Math.Max(1, query.Page);
        query.PageSize = Math.Clamp(query.PageSize, 1, 50);
        var paged = await _articles.GetPagedAsync(query, null, cancellationToken);
        return ResolvePaged(paged);
    }

    public Task<IReadOnlyList<ArticleListItemDto>> GetFeaturedAsync(
        string? language,
        int take,
        CancellationToken cancellationToken = default
    )
    {
        var clamped = take <= 0 ? 5 : Math.Min(take, 10);
        return _articles.GetFeaturedAsync(language, clamped, cancellationToken);
    }

    public async Task<Result<ArticleDetailDto>> GetBySlugAsync(
        string slug,
        bool trackView,
        CancellationToken cancellationToken = default
    )
    {
        var dto = await _articles.GetDetailBySlugAsync(slug, null, cancellationToken);
        if (dto is null)
            return Result<ArticleDetailDto>.NotFound("Article not found.");

        if (trackView)
            await _articles.IncrementViewCountAsync(dto.Id, cancellationToken);

        return Result<ArticleDetailDto>.Success(ResolveDetail(dto));
    }

    public async Task<Result<ArticleDetailDto>> GetForEditAsync(
        Guid id,
        CancellationToken cancellationToken = default
    )
    {
        var article = await _articles.GetWithTagsAsync(id, cancellationToken);
        if (article is null)
            return Result<ArticleDetailDto>.NotFound("Article not found.");

        var dto = await _articles.GetDetailBySlugAsync(
            article.Slug,
            null,
            cancellationToken,
            publishedSiblingsOnly: false
        );
        return dto is null
            ? Result<ArticleDetailDto>.NotFound("Article not found.")
            : Result<ArticleDetailDto>.Success(ResolveDetail(dto));
    }

    public async Task<Result<ArticleDetailDto>> CreateAsync(
        CreateArticleRequest request,
        Guid authorId,
        CancellationToken cancellationToken = default
    )
    {
        if (!await _categories.ExistsAsync(request.CategoryId, cancellationToken))
            return Result<ArticleDetailDto>.Validation("The selected category does not exist.");

        var slug = await GenerateUniqueSlugAsync(
            request.Title,
            request.Language,
            null,
            cancellationToken
        );
        var tags = await _tags.GetOrCreateByNamesAsync(
            request.Tags,
            request.Language,
            cancellationToken
        );

        var newId = Guid.NewGuid();
        var translationGroupId = await ResolveTranslationGroupAsync(
            request.TranslationOfArticleId,
            newId,
            cancellationToken
        );

        var article = new Article
        {
            Id = newId,
            Title = request.Title.Trim(),
            Slug = slug,
            Summary = request.Summary,
            ContentMarkdown = request.ContentMarkdown,
            CoverImageUrl = _urls.Normalize(request.CoverImageUrl),
            Status = request.Status,
            CategoryId = request.CategoryId,
            AuthorId = authorId,
            Language = request.Language,
            PublishedAt = request.Status == ArticleStatus.Published ? DateTime.UtcNow : null,
            TranslationGroupId = translationGroupId,
            IsFeatured = request.IsFeatured,
        };

        foreach (var tag in tags)
            article.ArticleTags.Add(new ArticleTag { ArticleId = article.Id, TagId = tag.Id });

        await _articles.AddAsync(article, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (article.Status == ArticleStatus.Published)
            _debouncer.Schedule();

        var dto = await _articles.GetDetailBySlugAsync(slug, null, cancellationToken);
        return Result<ArticleDetailDto>.Success(ResolveDetail(dto!));
    }

    public async Task<Result<ArticleDetailDto>> UpdateAsync(
        Guid id,
        UpdateArticleRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var article = await _articles.GetWithTagsAsync(id, cancellationToken);
        if (article is null)
            return Result<ArticleDetailDto>.NotFound("Article not found.");

        if (!await _categories.ExistsAsync(request.CategoryId, cancellationToken))
            return Result<ArticleDetailDto>.Validation("The selected category does not exist.");

        if (!string.Equals(article.Title, request.Title.Trim(), StringComparison.Ordinal))
            article.Slug = await GenerateUniqueSlugAsync(
                request.Title,
                request.Language,
                article.Id,
                cancellationToken
            );

        article.Title = request.Title.Trim();
        article.Summary = request.Summary;
        article.ContentMarkdown = request.ContentMarkdown;
        article.CoverImageUrl = _urls.Normalize(request.CoverImageUrl);
        article.CategoryId = request.CategoryId;
        article.Language = request.Language;

        // Translation-group linking:
        // - Providing a TranslationOfArticleId links (or re-links) this article to that group.
        // - Omitting it (null) unlinks this article from any existing group.
        if (request.TranslationOfArticleId.HasValue)
        {
            article.TranslationGroupId = await ResolveTranslationGroupAsync(
                request.TranslationOfArticleId,
                article.Id,
                cancellationToken
            );
        }
        else
        {
            article.TranslationGroupId = null;
        }

        if (request.Status == ArticleStatus.Published && article.PublishedAt is null)
            article.PublishedAt = DateTime.UtcNow;
        article.Status = request.Status;
        article.IsFeatured = request.IsFeatured;

        var tags = await _tags.GetOrCreateByNamesAsync(
            request.Tags,
            request.Language,
            cancellationToken
        );
        article.ArticleTags.Clear();
        foreach (var tag in tags)
            article.ArticleTags.Add(new ArticleTag { ArticleId = article.Id, TagId = tag.Id });

        _articles.Update(article);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (article.Status == ArticleStatus.Published)
            _debouncer.Schedule();

        var dto = await _articles.GetDetailBySlugAsync(article.Slug, null, cancellationToken);
        return Result<ArticleDetailDto>.Success(ResolveDetail(dto!));
    }

    public async Task<Result> SetFeaturedAsync(
        Guid id,
        bool isFeatured,
        CancellationToken cancellationToken = default
    )
    {
        var article = await _articles.GetByIdAsync(id, cancellationToken);
        if (article is null)
            return Result.NotFound("Article not found.");

        article.IsFeatured = isFeatured;
        _articles.Update(article);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // Featuring affects the public home page, so trigger a rebuild when it's live.
        if (article.Status == ArticleStatus.Published)
            _debouncer.Schedule();

        return Result.Success();
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var article = await _articles.GetByIdAsync(id, cancellationToken);
        if (article is null)
            return Result.NotFound("Article not found.");

        _articles.Remove(article);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        _debouncer.Schedule();
        return Result.Success();
    }

    private ArticleDetailDto ResolveDetail(ArticleDetailDto dto) =>
        dto with
        {
            CoverImageUrl = _urls.Resolve(dto.CoverImageUrl),
        };

    private ArticleListItemDto ResolveListItem(ArticleListItemDto dto) =>
        dto with
        {
            CoverImageUrl = _urls.Resolve(dto.CoverImageUrl),
        };

    private PagedResult<ArticleListItemDto> ResolvePaged(PagedResult<ArticleListItemDto> paged) =>
        new(
            paged.Items.Select(ResolveListItem).ToList(),
            paged.Page,
            paged.PageSize,
            paged.TotalCount
        );

    /// <summary>
    /// Resolves (or creates) a translation group for the given target article.
    /// <para>
    /// • If <paramref name="translationOfArticleId"/> is null, returns null (no group).<br/>
    /// • If the target article already belongs to a group, returns that group's id.<br/>
    /// • Otherwise mints a new Guid, assigns it to the target article (persisted immediately),
    ///   and returns it.<br/>
    /// • Self-references (target == current article) are silently ignored → returns null.
    /// </para>
    /// </summary>
    private async Task<Guid?> ResolveTranslationGroupAsync(
        Guid? translationOfArticleId,
        Guid? currentArticleId,
        CancellationToken cancellationToken
    )
    {
        if (translationOfArticleId is null)
            return null;

        // Ignore self-reference
        if (translationOfArticleId == currentArticleId)
            return null;

        var target = await _articles.GetByIdAsync(translationOfArticleId.Value, cancellationToken);
        if (target is null)
            return null;

        if (target.TranslationGroupId.HasValue)
            return target.TranslationGroupId;

        // Mint a new group and assign it to the target article as well
        var groupId = Guid.NewGuid();
        target.TranslationGroupId = groupId;
        _articles.Update(target);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return groupId;
    }

    private async Task<string> GenerateUniqueSlugAsync(
        string title,
        string language,
        Guid? excludeId,
        CancellationToken cancellationToken
    )
    {
        var baseSlug = Slug.Generate(title);
        var candidate = baseSlug;
        var suffix = 2;

        while (await _articles.SlugExistsAsync(candidate, language, excludeId, cancellationToken))
            candidate = $"{baseSlug}-{suffix++}";

        return candidate;
    }
}
