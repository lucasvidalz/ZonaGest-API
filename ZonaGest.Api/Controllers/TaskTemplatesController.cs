using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZonaGest.Api.Extensions;
using ZonaGest.Application.Abstractions;
using ZonaGest.Application.Dtos;

namespace ZonaGest.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/task-templates")]
public class TaskTemplatesController(IZonaGestAppService app) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var current = User.ToCurrentUser();
        return Ok(await app.GetTaskTemplatesAsync(current, ct));
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Upsert([FromBody] TaskTemplateDto dto, CancellationToken ct)
    {
        await app.UpsertTaskTemplateAsync(User.ToCurrentUser(), dto, ct);
        return NoContent();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "ADMIN")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        try
        {
            await app.DeleteTaskTemplateAsync(User.ToCurrentUser(), id, ct);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
