using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZonaGest.Application.Abstractions;
using ZonaGest.Application.Dtos;

using ZonaGest.Api.Extensions;

namespace ZonaGest.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IZonaGestAppService app) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto request, CancellationToken ct)
    {
        var result = await app.LoginAsync(request, ct);
        if (result == null) return Unauthorized(new { message = "Credenciais inválidas." });
        return Ok(result);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var current = User.ToCurrentUser();
        var u = await app.GetUserByIdAsync(current, current.Id.ToString(), ct);
        if (u == null) return Unauthorized();
        return Ok(u);
    }
}
