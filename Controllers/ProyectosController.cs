using GestorProyectosAPI.DTOs;
using GestorProyectosAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestorProyectosAPI.Controllers;

[Authorize]
[Route("api/v1/proyectos")]
public class ProyectosController : ApiControllerBase
{
    private readonly IProyectoService _proyectos;

    public ProyectosController(IProyectoService proyectos) => _proyectos = proyectos;

    /// <summary>Lista los proyectos donde el usuario es propietario o miembro.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProyectoDto>>> GetAll()
        => Ok(await _proyectos.ListAsync(CurrentUserId));

    /// <summary>Detalle de un proyecto (solo con acceso).</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProyectoDto>> GetById(int id)
        => Ok(await _proyectos.GetAsync(id, CurrentUserId));

    /// <summary>Crea un proyecto (el creador queda como Owner).</summary>
    [HttpPost]
    public async Task<ActionResult<ProyectoDto>> Create([FromBody] ProyectoCreateDto dto)
    {
        var creado = await _proyectos.CreateAsync(CurrentUserId, dto);
        return CreatedAtAction(nameof(GetById), new { id = creado.Id }, creado);
    }

    /// <summary>Modifica un proyecto (Owner o Editor).</summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProyectoDto>> Update(int id, [FromBody] ProyectoUpdateDto dto)
        => Ok(await _proyectos.UpdateAsync(id, CurrentUserId, dto));

    /// <summary>Elimina un proyecto (solo Owner y sin tareas asociadas).</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _proyectos.DeleteAsync(id, CurrentUserId);
        return NoContent();
    }

    /// <summary>Lista los miembros del proyecto.</summary>
    [HttpGet("{id:int}/miembros")]
    public async Task<ActionResult<IEnumerable<MiembroDto>>> GetMiembros(int id)
        => Ok(await _proyectos.ListMiembrosAsync(id, CurrentUserId));

    /// <summary>Invita a un miembro por email (solo Owner).</summary>
    [HttpPost("{id:int}/miembros")]
    public async Task<ActionResult<MiembroDto>> InvitarMiembro(int id, [FromBody] InvitarMiembroDto dto)
        => Ok(await _proyectos.InvitarMiembroAsync(id, CurrentUserId, dto));

    /// <summary>Cambia el rol de un miembro (solo Owner).</summary>
    [HttpPut("{id:int}/miembros/{userId:int}")]
    public async Task<ActionResult<MiembroDto>> CambiarRol(int id, int userId, [FromBody] CambiarRolDto dto)
        => Ok(await _proyectos.CambiarRolAsync(id, CurrentUserId, userId, dto));

    /// <summary>Remueve un miembro del proyecto (solo Owner).</summary>
    [HttpDelete("{id:int}/miembros/{userId:int}")]
    public async Task<IActionResult> RemoverMiembro(int id, int userId)
    {
        await _proyectos.RemoverMiembroAsync(id, CurrentUserId, userId);
        return NoContent();
    }
}
