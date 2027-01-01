using Microsoft.AspNetCore.Mvc;
using Noir.Application.Admin;

namespace Noir.Api.Controllers;

[ApiController]
[Route("api/settings")]
public class SettingsController : ControllerBase
{
    private readonly SettingsService _settings;

    public SettingsController(SettingsService settings)
    {
        _settings = settings;
    }

    // GET /api/settings: what the storefront needs to show (WhatsApp number, payment numbers, delivery fee, notice).
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        return Ok(await _settings.GetAsync(cancellationToken));
    }
}
