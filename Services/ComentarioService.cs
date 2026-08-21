using GestorProyectosAPI.Common;
using GestorProyectosAPI.DTOs;
using GestorProyectosAPI.Models;
using GestorProyectosAPI.Repositories;
using Microsoft.EntityFrameworkCore;

namespace GestorProyectosAPI.Services;

public interface IComentarioService
{
    Task<IEnumerable<ComentarioDto>> ListAsync(int tareaId, int usuarioId);
    Task<ComentarioDto> AddAsync(int tareaId, int usuarioId, ComentarioCreateDto dto);
    Task<ComentarioDto> UpdateAsync(int comentarioId, int usuarioId, ComentarioUpdateDto dto);
    Task DeleteAsync(int comentarioId, int usuarioId);
}

public class ComentarioService : IComentarioService
{
    private readonly IRepository<Comentario> _comentarios;
    private readonly IRepository<Tarea> _tareas;
    private readonly IProjectAccessService _access;
    private readonly ILogger<ComentarioService> _logger;

    public ComentarioService(
        IRepository<Comentario> comentarios,
        IRepository<Tarea> tareas,
        IProjectAccessService access,
        ILogger<ComentarioService> logger)
    {
        _comentarios = comentarios;
        _tareas = tareas;
        _access = access;
        _logger = logger;
    }

    public async Task<IEnumerable<ComentarioDto>> ListAsync(int tareaId, int usuarioId)
    {
        var proyectoId = await GetProyectoIdOr404(tareaId);
        await _access.RequireAccessAsync(proyectoId, usuarioId);

        return await _comentarios.Query(tracking: false)
            .Where(c => c.TareaId == tareaId)
            .OrderBy(c => c.FechaCreacion)
            .Select(c => new ComentarioDto
            {
                Id = c.Id,
                Contenido = c.Contenido,
                FechaCreacion = c.FechaCreacion,
                TareaId = c.TareaId,
                UsuarioId = c.UsuarioId,
                UsuarioNombre = c.Usuario.Nombre
            })
            .ToListAsync();
    }

    public async Task<ComentarioDto> AddAsync(int tareaId, int usuarioId, ComentarioCreateDto dto)
    {
        var proyectoId = await GetProyectoIdOr404(tareaId);
        // Viewer es solo lectura: solo Owner/Editor pueden comentar.
        await _access.RequireRolAsync(proyectoId, usuarioId, RolProyecto.Owner, RolProyecto.Editor);

        var comentario = new Comentario
        {
            Contenido = dto.Contenido.Trim(),
            TareaId = tareaId,
            UsuarioId = usuarioId,
            FechaCreacion = DateTime.UtcNow
        };
        await _comentarios.AddAsync(comentario);
        await _comentarios.SaveChangesAsync();
        _logger.LogInformation("Comentario {Id} agregado a tarea {TareaId} por usuario {UsuarioId}", comentario.Id, tareaId, usuarioId);

        return await _comentarios.Query(tracking: false)
            .Where(c => c.Id == comentario.Id)
            .Select(c => new ComentarioDto
            {
                Id = c.Id,
                Contenido = c.Contenido,
                FechaCreacion = c.FechaCreacion,
                TareaId = c.TareaId,
                UsuarioId = c.UsuarioId,
                UsuarioNombre = c.Usuario.Nombre
            })
            .FirstAsync();
    }

    public async Task<ComentarioDto> UpdateAsync(int comentarioId, int usuarioId, ComentarioUpdateDto dto)
    {
        var comentario = await _comentarios.GetByIdAsync(comentarioId)
            ?? throw ApiException.NotFound("El comentario no existe.");

        // Regla: un usuario solo puede editar sus propios comentarios.
        if (comentario.UsuarioId != usuarioId)
            throw ApiException.Forbidden("Solo puedes editar tus propios comentarios.");

        comentario.Contenido = dto.Contenido.Trim();
        _comentarios.Update(comentario);
        await _comentarios.SaveChangesAsync();
        _logger.LogInformation("Comentario {Id} editado por usuario {UsuarioId}", comentarioId, usuarioId);

        return await _comentarios.Query(tracking: false)
            .Where(c => c.Id == comentarioId)
            .Select(c => new ComentarioDto
            {
                Id = c.Id,
                Contenido = c.Contenido,
                FechaCreacion = c.FechaCreacion,
                TareaId = c.TareaId,
                UsuarioId = c.UsuarioId,
                UsuarioNombre = c.Usuario.Nombre
            })
            .FirstAsync();
    }

    public async Task DeleteAsync(int comentarioId, int usuarioId)
    {
        var comentario = await _comentarios.GetByIdAsync(comentarioId)
            ?? throw ApiException.NotFound("El comentario no existe.");

        // Regla: un usuario solo puede eliminar sus propios comentarios.
        if (comentario.UsuarioId != usuarioId)
            throw ApiException.Forbidden("Solo puedes eliminar tus propios comentarios.");

        _comentarios.Remove(comentario);
        await _comentarios.SaveChangesAsync();
        _logger.LogInformation("Comentario {Id} eliminado por usuario {UsuarioId}", comentarioId, usuarioId);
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
