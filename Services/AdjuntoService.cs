using GestorProyectosAPI.Common;
using GestorProyectosAPI.DTOs;
using GestorProyectosAPI.Models;
using GestorProyectosAPI.Repositories;
using Microsoft.EntityFrameworkCore;

namespace GestorProyectosAPI.Services;

public record ArchivoDescarga(byte[] Contenido, string ContentType, string NombreArchivo);

public interface IAdjuntoService
{
    Task<IEnumerable<AdjuntoDto>> ListAsync(int tareaId, int usuarioId);
    Task<AdjuntoDto> UploadAsync(int tareaId, int usuarioId, IFormFile archivo);
    Task<ArchivoDescarga> DownloadAsync(int adjuntoId, int usuarioId);
    Task DeleteAsync(int adjuntoId, int usuarioId);
}

public class AdjuntoService : IAdjuntoService
{
    public const long MaxBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly HashSet<string> TiposPermitidos = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/gif", "image/webp", "application/pdf"
    };

    private readonly IRepository<Adjunto> _adjuntos;
    private readonly IRepository<Tarea> _tareas;
    private readonly IProjectAccessService _access;
    private readonly ILogger<AdjuntoService> _logger;

    public AdjuntoService(IRepository<Adjunto> adjuntos, IRepository<Tarea> tareas, IProjectAccessService access, ILogger<AdjuntoService> logger)
    {
        _adjuntos = adjuntos;
        _tareas = tareas;
        _access = access;
        _logger = logger;
    }

    public async Task<IEnumerable<AdjuntoDto>> ListAsync(int tareaId, int usuarioId)
    {
        var proyectoId = await GetProyectoIdOr404(tareaId);
        await _access.RequireAccessAsync(proyectoId, usuarioId);

        return await _adjuntos.Query(tracking: false)
            .Where(a => a.TareaId == tareaId)
            .OrderByDescending(a => a.FechaSubida)
            .Select(a => new AdjuntoDto
            {
                Id = a.Id,
                NombreArchivo = a.NombreArchivo,
                ContentType = a.ContentType,
                TamanoBytes = a.TamanoBytes,
                FechaSubida = a.FechaSubida,
                TareaId = a.TareaId
            })
            .ToListAsync();
    }

    public async Task<AdjuntoDto> UploadAsync(int tareaId, int usuarioId, IFormFile archivo)
    {
        var proyectoId = await GetProyectoIdOr404(tareaId);
        await _access.RequireRolAsync(proyectoId, usuarioId, RolProyecto.Owner, RolProyecto.Editor);

        if (archivo is null || archivo.Length == 0)
            throw ApiException.BadRequest("No se recibió ningún archivo.");
        if (archivo.Length > MaxBytes)
            throw ApiException.BadRequest("El archivo supera el tamaño máximo de 5 MB.");
        if (!TiposPermitidos.Contains(archivo.ContentType))
            throw ApiException.BadRequest("Tipo de archivo no permitido. Solo imágenes (jpeg, png, gif, webp) y PDF.");

        using var ms = new MemoryStream();
        await archivo.CopyToAsync(ms);
        var bytes = ms.ToArray();

        var adjunto = new Adjunto
        {
            NombreArchivo = Path.GetFileName(archivo.FileName),
            RutaRelativa = $"tareas/{tareaId}/{Guid.NewGuid():N}",
            ContentType = archivo.ContentType,
            TamanoBytes = bytes.LongLength,
            Contenido = bytes,
            FechaSubida = DateTime.UtcNow,
            TareaId = tareaId
        };
        await _adjuntos.AddAsync(adjunto);
        await _adjuntos.SaveChangesAsync();
        _logger.LogInformation("Adjunto {Id} subido a tarea {TareaId}", adjunto.Id, tareaId);

        return new AdjuntoDto
        {
            Id = adjunto.Id,
            NombreArchivo = adjunto.NombreArchivo,
            ContentType = adjunto.ContentType,
            TamanoBytes = adjunto.TamanoBytes,
            FechaSubida = adjunto.FechaSubida,
            TareaId = adjunto.TareaId
        };
    }

    public async Task<ArchivoDescarga> DownloadAsync(int adjuntoId, int usuarioId)
    {
        var adjunto = await _adjuntos.Query(tracking: false)
            .Include(a => a.Tarea)
            .FirstOrDefaultAsync(a => a.Id == adjuntoId)
            ?? throw ApiException.NotFound("El adjunto no existe.");

        await _access.RequireAccessAsync(adjunto.Tarea.ProyectoId, usuarioId);
        return new ArchivoDescarga(adjunto.Contenido, adjunto.ContentType, adjunto.NombreArchivo);
    }

    public async Task DeleteAsync(int adjuntoId, int usuarioId)
    {
        var adjunto = await _adjuntos.Query()
            .Include(a => a.Tarea)
            .FirstOrDefaultAsync(a => a.Id == adjuntoId)
            ?? throw ApiException.NotFound("El adjunto no existe.");

        await _access.RequireRolAsync(adjunto.Tarea.ProyectoId, usuarioId, RolProyecto.Owner, RolProyecto.Editor);

        _adjuntos.Remove(adjunto);
        await _adjuntos.SaveChangesAsync();
    }

    private async Task<int> GetProyectoIdOr404(int tareaId)
    {
        var proyectoId = await _tareas.Query(tracking: false)
            .Where(t => t.Id == tareaId)
            .Select(t => (int?)t.ProyectoId)
            .FirstOrDefaultAsync();
        return proyectoId ?? throw ApiException.NotFound("La tarea no existe.");
    }
}
