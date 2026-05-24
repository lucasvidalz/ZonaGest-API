using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZonaGest.Application.Abstractions;
using ZonaGest.Application.Dtos;
using ZonaGest.Domain;
using ZonaGest.Infrastructure.Auth;

using ZonaGest.Api.Extensions;

namespace ZonaGest.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IZonaGestAppService app, IConfiguration configuration, IJwtTokenService jwt)
    : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("jwt-check")]
    public IActionResult JwtCheck()
    {
        try
        {
            var (key, issuer, audience, expiry) = JwtConfiguration.Resolve(configuration);
            var token = jwt.CreateToken(Guid.Parse("11111111-1111-1111-1111-111111111111"), UserProfileType.ADMIN);
            return Ok(new
            {
                ok = true,
                issuer,
                audience,
                expiryMinutes = expiry,
                keyLengthBytes = System.Text.Encoding.UTF8.GetBytes(key).Length,
                sampleTokenLength = token.Length,
            });
        }
        catch (Exception ex)
        {
            return StatusCode(503, new { ok = false, message = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request, CancellationToken ct)
    {
        try
        {
            var result = await app.LoginAsync(request, ct);
            if (result == null)
                return Unauthorized(new { message = "Credenciais inválidas." });

            // Objeto anónimo evita falhas de serialização de records em alguns hosts.
            return Ok(new
            {
                accessToken = result.AccessToken,
                user = result.User,
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Erro ao autenticar.", detail = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpPost("register-admin")]
    public async Task<IActionResult> RegisterAdmin([FromBody] RegisterAdminRequestDto request, CancellationToken ct)
    {
        try
        {
            var result = await app.RegisterAdminAsync(request, ct);
            if (result == null)
                return Conflict(new { message = "E-mail já cadastrado." });

            return Ok(new { accessToken = result.AccessToken, user = result.User });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "Erro ao cadastrar.", detail = ex.Message });
        }
    }

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequestDto request, CancellationToken ct)
    {
        try
        {
            await app.ChangePasswordAsync(User.ToCurrentUser(), request, ct);
            var u = await app.GetUserByIdAsync(User.ToCurrentUser(), User.ToCurrentUser().Id.ToString(), ct);
            return Ok(new { message = "Senha atualizada.", user = u });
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
