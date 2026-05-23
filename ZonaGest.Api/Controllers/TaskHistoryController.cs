using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZonaGest.Api.Extensions;
using ZonaGest.Application.Abstractions;
using ZonaGest.Application.Dtos;

namespace ZonaGest.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/task-history")]
public class TaskHistoryController(IZonaGestAppService app) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? userId = null,
        CancellationToken ct = default)
    {
        var current = User.ToCurrentUser();
        return Ok(await app.GetTaskHistoryAsync(current, page, pageSize, userId, ct));
    }

    [HttpPost("{taskId}")]
    public async Task<IActionResult> Append(string taskId, [FromBody] TaskHistoryCreateDto dto, CancellationToken ct)
    {
        try
        {
            await app.AppendTaskHistoryAsync(User.ToCurrentUser(), taskId, dto, ct);
            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
}
