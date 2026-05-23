using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZonaGest.Api.Extensions;
using ZonaGest.Application.Abstractions;
using ZonaGest.Application.Dtos;

namespace ZonaGest.Api.Controllers;

[ApiController]
[Authorize(Roles = "ADMIN")]
[Route("api/[controller]")]
public class EmployeesController(IZonaGestAppService app) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var current = User.ToCurrentUser();
        return Ok(await app.GetEmployeesAsync(current, page, pageSize, ct));
    }

    [HttpPost]
    public async Task<IActionResult> Upsert([FromBody] EmployeeUpsertRequestDto dto, CancellationToken ct)
    {
        try
        {
            await app.UpsertEmployeeAsync(User.ToCurrentUser(), dto, ct);
            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        try
        {
            await app.DeleteEmployeeAsync(User.ToCurrentUser(), id, ct);
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
