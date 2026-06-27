using Microsoft.AspNetCore.Mvc;
using SportInsight.Core.Interfaces.Services;

namespace SportInsight.API.Controllers;

[Route("api/[controller]")]
public class TagsController : ApiControllerBase
{
    private readonly ITagService _tags;

    public TagsController(ITagService tags) => _tags = tags;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? lang, CancellationToken ct) =>
        Ok(await _tags.GetAllAsync(lang, ct));

    [HttpGet("popular")]
    public async Task<IActionResult> GetPopular(
        [FromQuery] int take = 12,
        [FromQuery] string? lang = null,
        CancellationToken ct = default
    ) => Ok(await _tags.GetPopularAsync(take, lang, ct));
}
