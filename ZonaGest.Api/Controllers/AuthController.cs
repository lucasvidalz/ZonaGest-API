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
        try
        {
            var result = await app.LoginAsync(request, ct);
            if (result == null) return Unauthorized(new { message = "Credenciais inválidas." });
            return Ok(result);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("Jwt", StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(503, new { message = ex.Message });
        }
    }

    /// <summary>Cadastro de administrador pelo aplicativo. Funcionários são cadastrados depois, pela equipe (admin autenticado).</summary>
    [AllowAnonymous]
    [HttpPost("register-admin")]
    public async Task<ActionResult<LoginResponseDto>> RegisterAdmin([FromBody] RegisterAdminRequestDto request, CancellationToken ct)
    {
        try
        {
            var result = await app.RegisterAdminAsync(request, ct);
            if (result == null) return Conflict(new { message = "E-mail já cadastrado." });
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        if (!User.TryGetCurrentUser(out var current) || current == null)
            return Unauthorized();
        var u = await app.GetUserByIdAsync(current, current.Id.ToString(), ct);
        if (u == null) return Unauthorized();
        return Ok(u);
    }
}
