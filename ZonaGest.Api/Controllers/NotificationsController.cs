using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZonaGest.Api.Extensions;
using ZonaGest.Application.Abstractions;

namespace ZonaGest.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class NotificationsController(IZonaGestAppService app) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var current = User.ToCurrentUser();
        return Ok(await app.GetNotificationsAsync(current, page, pageSize, ct));
    }

    [HttpPatch("{id}/read")]
    public async Task<IActionResult> MarkRead(string id, CancellationToken ct)
    {
        await app.MarkNotificationReadAsync(User.ToCurrentUser(), id, ct);
        return NoContent();
    }
}
