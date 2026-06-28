using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SportInsight.Core.DTOs.Articles;
using SportInsight.Core.DTOs.Comments;
using SportInsight.Core.Enums;
using SportInsight.Core.Interfaces.Services;

namespace SportInsight.API.Controllers;

[Route("api/[controller]")]
public class ArticlesController : ApiControllerBase
{
    private readonly IArticleService _articles;
    private readonly ICommentService _comments;
    private readonly ILikeService _likes;

    public ArticlesController(
        IArticleService articles,
        ICommentService comments,
        ILikeService likes
    )
    {
        _articles = articles;
        _comments = comments;
        _likes = likes;
    }

    // GET api/articles?categorySlug=&tagSlug=&search=&sort=&page=&pageSize=&lang=
    [HttpGet]
    public async Task<IActionResult> GetPaged(
        [FromQuery] ArticleQuery query,
        [FromQuery(Name = "lang")] string? lang,
        CancellationToken ct
    )
    {
        query.Status = ArticleStatus.Published; // public listing only shows published
        query.Language = lang; // canonical public language filter param is `lang`
        return Ok(await _articles.GetPagedAsync(query, ct));
    }

    [HttpGet("featured")]
    public async Task<IActionResult> GetFeatured(
        [FromQuery] string? lang,
        [FromQuery] int take = 5,
        CancellationToken ct = default
    ) => Ok(await _articles.GetFeaturedAsync(lang, take, ct));

    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? lang = null,
        CancellationToken ct = default
    )
    {
        var query = new ArticleQuery
        {
            Search = q,
            Page = page,
            PageSize = pageSize,
            Status = ArticleStatus.Published,
            Language = lang,
        };
        return Ok(await _articles.GetPagedAsync(query, ct));
    }

    // trackView=false lets the SSG prerender fetch full content without inflating views.
    [HttpGet("{slug}")]
    public async Task<IActionResult> GetBySlug(
        string slug,
        CancellationToken ct,
        [FromQuery] bool trackView = true
    )
    {
        var result = await _articles.GetBySlugAsync(slug, trackView, ct);
        if (!result.Succeeded)
            return HandleError(result);

        // Hide unpublished articles from the public unless the caller is staff.
        if (result.Value!.Status != ArticleStatus.Published && !IsAdminOrEditor)
            return NotFound();

        return Ok(result.Value);
    }

    [HttpGet("{articleId:guid}/comments")]
    public async Task<IActionResult> GetComments(Guid articleId, CancellationToken ct) =>
        Ok(await _comments.GetForArticleAsync(articleId, ct));

    [AllowAnonymous]
    [EnableRateLimiting("comments")]
    [HttpPost("{articleId:guid}/comments/guest")]
    public async Task<IActionResult> AddGuestComment(
        Guid articleId,
        GuestCommentRequest request,
        CancellationToken ct
    )
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _comments.CreateGuestAsync(articleId, request, ip, ct);
        return result.Succeeded ? Ok(result.Value) : HandleError(result);
    }

    [Authorize]
    [HttpPost("{articleId:guid}/comments")]
    public async Task<IActionResult> AddComment(
        Guid articleId,
        CreateCommentRequest request,
        CancellationToken ct
    )
    {
        if (UserId is not { } id)
            return Unauthorized();
        var result = await _comments.CreateAsync(articleId, request, id, ct);
        return result.Succeeded ? Ok(result.Value) : HandleError(result);
    }

    [Authorize]
    [HttpPost("{articleId:guid}/like")]
    public async Task<IActionResult> ToggleLike(Guid articleId, CancellationToken ct)
    {
        if (UserId is not { } id)
            return Unauthorized();
        var result = await _likes.ToggleAsync(articleId, id, ct);
        return result.Succeeded ? Ok(result.Value) : HandleError(result);
    }

    public record GuestLikeRequest(bool Liked);

    [AllowAnonymous]
    [EnableRateLimiting("comments")]
    [HttpPost("{articleId:guid}/like/guest")]
    public async Task<IActionResult> GuestLike(
        Guid articleId,
        GuestLikeRequest request,
        CancellationToken ct
    )
    {
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "";
        var result = await _likes.AdjustAnonymousAsync(articleId, request.Liked, ip, ct);
        return result.Succeeded ? Ok(result.Value) : HandleError(result);
    }
}
