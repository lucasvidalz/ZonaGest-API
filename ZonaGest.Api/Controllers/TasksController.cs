using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZonaGest.Api.Extensions;
using ZonaGest.Application.Abstractions;
using ZonaGest.Application.Dtos;
using ZonaGest.Domain;

namespace ZonaGest.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TasksController(IZonaGestAppService app) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] TaskStatusType? status = null,
        CancellationToken ct = default)
    {
        var current = User.ToCurrentUser();
        return Ok(await app.GetTasksAsync(current, page, pageSize, status, ct));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id, CancellationToken ct)
    {
        var task = await app.GetTaskByIdAsync(User.ToCurrentUser(), id, ct);
        return task == null ? NotFound() : Ok(task);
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
