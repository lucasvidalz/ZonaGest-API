using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZonaGest.Api.Extensions;
using ZonaGest.Application.Abstractions;

namespace ZonaGest.Api.Controllers;

[ApiController]
[Authorize(Roles = "ADMIN")]
[Route("api/[controller]")]
public class ReportsController(IZonaGestAppService app) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Summary(CancellationToken ct)
    {
        try
        {
            var current = User.ToCurrentUser();
            return Ok(await app.GetReportsAsync(current, ct));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
}
