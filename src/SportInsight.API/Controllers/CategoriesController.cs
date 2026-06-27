using Microsoft.AspNetCore.Mvc;
using SportInsight.Core.Interfaces.Services;

namespace SportInsight.API.Controllers;

[Route("api/[controller]")]
public class CategoriesController : ApiControllerBase
{
    private readonly ICategoryService _categories;

    public CategoriesController(ICategoryService categories) => _categories = categories;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? lang, CancellationToken ct) =>
        Ok(await _categories.GetAllAsync(lang, ct));
}
