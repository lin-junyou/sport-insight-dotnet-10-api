using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportInsight.Core.DTOs.Articles;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces.Services;

namespace SportInsight.API.Controllers.Admin;

[Authorize(Roles = $"{RoleNames.Admin},{RoleNames.Editor}")]
[Route("api/admin/articles")]
public class AdminArticlesController : ApiControllerBase
{
    private readonly IArticleService _articles;

    public AdminArticlesController(IArticleService articles) => _articles = articles;

    [HttpGet]
    public async Task<IActionResult> GetPaged(
        [FromQuery] ArticleQuery query,
        CancellationToken ct
    ) => Ok(await _articles.GetPagedAsync(query, ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetForEdit(Guid id, CancellationToken ct) =>
        FromResult(await _articles.GetForEditAsync(id, ct));

    [HttpPost]
    public async Task<IActionResult> Create(CreateArticleRequest request, CancellationToken ct)
    {
        if (UserId is not { } authorId)
            return Unauthorized();
        var result = await _articles.CreateAsync(request, authorId, ct);
        return result.Succeeded
            ? CreatedAtAction(nameof(GetForEdit), new { id = result.Value!.Id }, result.Value)
            : HandleError(result);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        UpdateArticleRequest request,
        CancellationToken ct
    ) => FromResult(await _articles.UpdateAsync(id, request, ct));

    [HttpPatch("{id:guid}/featured")]
    public async Task<IActionResult> SetFeatured(
        Guid id,
        SetFeaturedRequest request,
        CancellationToken ct
    ) => FromResult(await _articles.SetFeaturedAsync(id, request.IsFeatured, ct));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct) =>
        FromResult(await _articles.DeleteAsync(id, ct));
}
