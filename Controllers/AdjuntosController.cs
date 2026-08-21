using GestorProyectosAPI.DTOs;
using GestorProyectosAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestorProyectosAPI.Controllers;

[Authorize]
public class AdjuntosController : ApiControllerBase
{
    private readonly IAdjuntoService _adjuntos;

    public AdjuntosController(IAdjuntoService adjuntos) => _adjuntos = adjuntos;

    /// <summary>Lista los adjuntos de una tarea.</summary>
    [HttpGet("api/v1/tareas/{tareaId:int}/adjuntos")]
    public async Task<ActionResult<IEnumerable<AdjuntoDto>>> GetPorTarea(int tareaId)
        => Ok(await _adjuntos.ListAsync(tareaId, CurrentUserId));

    /// <summary>Sube un archivo a una tarea (multipart/form-data, máx 5 MB).</summary>
    [HttpPost("api/v1/tareas/{tareaId:int}/adjuntos")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<ActionResult<AdjuntoDto>> Upload(int tareaId, IFormFile archivo)
        => Ok(await _adjuntos.UploadAsync(tareaId, CurrentUserId, archivo));

    /// <summary>Descarga el archivo adjunto.</summary>
    [HttpGet("api/v1/adjuntos/{id:int}")]
    public async Task<IActionResult> Download(int id)
    {
        var archivo = await _adjuntos.DownloadAsync(id, CurrentUserId);
        return File(archivo.Contenido, archivo.ContentType, archivo.NombreArchivo);
    }

    /// <summary>Elimina un adjunto (Owner o Editor).</summary>
    [HttpDelete("api/v1/adjuntos/{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        await _adjuntos.DeleteAsync(id, CurrentUserId);
        return NoContent();
    }
}
