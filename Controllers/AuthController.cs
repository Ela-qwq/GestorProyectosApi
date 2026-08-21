using GestorProyectosAPI.DTOs;
using GestorProyectosAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestorProyectosAPI.Controllers;

[AllowAnonymous]
[Route("api/v1/auth")]
public class AuthController : ApiControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    /// <summary>Registra un nuevo usuario y devuelve tokens.</summary>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponseDto>> Register([FromBody] RegisterDto dto)
        => Ok(await _auth.RegisterAsync(dto));

    /// <summary>Inicia sesión y devuelve access + refresh token.</summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginDto dto)
        => Ok(await _auth.LoginAsync(dto));

    /// <summary>Renueva el access token usando el refresh token (rotación).</summary>
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponseDto>> Refresh([FromBody] RefreshDto dto)
        => Ok(await _auth.RefreshAsync(dto.RefreshToken));

    /// <summary>Invalida (revoca) el refresh token.</summary>
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshDto dto)
    {
        await _auth.LogoutAsync(dto.RefreshToken);
        return NoContent();
    }
}
