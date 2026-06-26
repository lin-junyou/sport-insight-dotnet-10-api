using Microsoft.AspNetCore.Mvc;
using SportInsight.Core.Interfaces.Services;

namespace SportInsight.API.Controllers;

[Route("api/[controller]")]
public class TagsController : ApiControllerBase
{
    private readonly ITagService _tags;

    public TagsController(ITagService tags) => _tags = tags;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct) =>
        Ok(await _tags.GetAllAsync(ct));

    [HttpGet("popular")]
    public async Task<IActionResult> GetPopular(
        [FromQuery] int take = 12,
        CancellationToken ct = default
    ) => Ok(await _tags.GetPopularAsync(take, ct));
}
