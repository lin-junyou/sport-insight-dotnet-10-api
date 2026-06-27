using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportInsight.Core.Interfaces.Services;

namespace SportInsight.API.Controllers;

[AllowAnonymous]
[Route("api/settings")]
public class SettingsController : ApiControllerBase
{
    private readonly ISettingsService _settings;

    public SettingsController(ISettingsService settings) => _settings = settings;

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) => Ok(await _settings.GetAsync(ct));
}
