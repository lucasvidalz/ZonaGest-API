using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZonaGest.Api.Extensions;
using ZonaGest.Application.Abstractions;
using ZonaGest.Application.Dtos;

namespace ZonaGest.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TasksController(IZonaGestAppService app) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var current = User.ToCurrentUser();
        return Ok(await app.GetTasksAsync(current, ct));
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Create([FromBody] TaskCreateRequestDto dto, CancellationToken ct)
    {
        await app.CreateTaskAsync(User.ToCurrentUser(), dto, ct);
        return NoContent();
    }

    [HttpPatch("{id}/status")]
    public async Task<IActionResult> PatchStatus(string id, [FromBody] TaskStatusPatchDto dto, CancellationToken ct)
    {
        try
        {
            await app.PatchTaskStatusAsync(User.ToCurrentUser(), id, dto, ct);
            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }
}
