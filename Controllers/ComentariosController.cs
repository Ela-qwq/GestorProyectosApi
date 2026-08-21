using GestorProyectosAPI.DTOs;
using GestorProyectosAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestorProyectosAPI.Controllers;

[Authorize]
public class ComentariosController : ApiControllerBase
{
    private readonly IComentarioService _comentarios;

    public ComentariosController(IComentarioService comentarios) => _comentarios = comentarios;

    /// <summary>Lista los comentarios de una tarea.</summary>
    [HttpGet("api/v1/tareas/{tareaId:int}/comentarios")]
    public async Task<ActionResult<IEnumerable<ComentarioDto>>> GetPorTarea(int tareaId)
        => Ok(await _comentarios.ListAsync(tareaId, CurrentUserId));

    /// <summary>Agrega un comentario a una tarea.</summary>
    [HttpPost("api/v1/tareas/{tareaId:int}/comentarios")]
    public async Task<ActionResult<ComentarioDto>> Create(int tareaId, [FromBody] ComentarioCreateDto dto)
        => Ok(await _comentarios.AddAsync(tareaId, CurrentUserId, dto));

    /// <summary>Edita un comentario (solo el autor).</summary>
    [HttpPut("api/v1/comentarios/{id:int}")]
    public async Task<ActionResult<ComentarioDto>> Update(int id, [FromBody] ComentarioUpdateDto dto)
        => Ok(await _comentarios.UpdateAsync(id, CurrentUserId, dto));

    /// <summary>Elimina un comentario (solo el autor).</summary>
    [HttpDelete("api/v1/comentarios/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _comentarios.DeleteAsync(id, CurrentUserId);
        return NoContent();
    }
}
