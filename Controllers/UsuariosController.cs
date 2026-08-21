using GestorProyectosAPI.DTOs;
using GestorProyectosAPI.Models;
using GestorProyectosAPI.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestorProyectosAPI.Controllers;

[Authorize]
[Route("api/v1/usuarios")]
public class UsuariosController : ApiControllerBase
{
    private readonly IRepository<Usuario> _usuarios;

    public UsuariosController(IRepository<Usuario> usuarios) => _usuarios = usuarios;

    /// <summary>Perfil del usuario autenticado.</summary>
    [HttpGet("me")]
    public async Task<ActionResult<UsuarioDto>> Me()
    {
        var u = await _usuarios.GetByIdAsync(CurrentUserId);
        if (u is null) return NotFound();
        return Ok(new UsuarioDto { Id = u.Id, Nombre = u.Nombre, Email = u.Email, FechaRegistro = u.FechaRegistro });
    }
}
