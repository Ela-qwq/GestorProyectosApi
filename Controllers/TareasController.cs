using GestorProyectosAPI.DTOs;
using GestorProyectosAPI.Models;
using GestorProyectosAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestorProyectosAPI.Controllers;

[Authorize]
public class TareasController : ApiControllerBase
{
    private readonly ITareaService _tareas;

    public TareasController(ITareaService tareas) => _tareas = tareas;

    /// <summary>Listado paginado de tareas de un proyecto, con filtros.</summary>
    [HttpGet("api/v1/proyectos/{projectId:int}/tareas")]
    public async Task<ActionResult<PagedResult<TareaDto>>> GetPorProyecto(
        int projectId,
        [FromQuery] EstadoTarea? estado,
        [FromQuery] PrioridadTarea? prioridad,
        [FromQuery] int? asignadoAId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
        => Ok(await _tareas.ListAsync(projectId, CurrentUserId, estado, prioridad, asignadoAId, page, pageSize));

    /// <summary>Detalle de una tarea.</summary>
    [HttpGet("api/v1/tareas/{id:int}")]
    public async Task<ActionResult<TareaDto>> GetById(int id)
        => Ok(await _tareas.GetAsync(id, CurrentUserId));

    /// <summary>Crea una tarea dentro de un proyecto (Owner o Editor).</summary>
    [HttpPost("api/v1/proyectos/{projectId:int}/tareas")]
    public async Task<ActionResult<TareaDto>> Create(int projectId, [FromBody] TareaCreateDto dto)
    {
        var creada = await _tareas.CreateAsync(projectId, CurrentUserId, dto);
        return CreatedAtAction(nameof(GetById), new { id = creada.Id }, creada);
    }

    /// <summary>Modifica una tarea (Owner o Editor).</summary>
    [HttpPut("api/v1/tareas/{id:int}")]
    public async Task<ActionResult<TareaDto>> Update(int id, [FromBody] TareaUpdateDto dto)
        => Ok(await _tareas.UpdateAsync(id, CurrentUserId, dto));

    /// <summary>Cambia solo el estado de la tarea (para el Kanban).</summary>
    [HttpPatch("api/v1/tareas/{id:int}/estado")]
    public async Task<ActionResult<TareaDto>> CambiarEstado(int id, [FromBody] CambiarEstadoDto dto)
        => Ok(await _tareas.CambiarEstadoAsync(id, CurrentUserId, dto));

    /// <summary>Elimina una tarea (Owner o Editor).</summary>
    [HttpDelete("api/v1/tareas/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _tareas.DeleteAsync(id, CurrentUserId);
        return NoContent();
    }
}
