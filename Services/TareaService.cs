using System.Linq.Expressions;
using GestorProyectosAPI.Common;
using GestorProyectosAPI.DTOs;
using GestorProyectosAPI.Models;
using GestorProyectosAPI.Repositories;
using Microsoft.EntityFrameworkCore;

namespace GestorProyectosAPI.Services;

public interface ITareaService
{
    Task<PagedResult<TareaDto>> ListAsync(int proyectoId, int usuarioId, EstadoTarea? estado, PrioridadTarea? prioridad, int? asignadoAId, int page, int pageSize);
    Task<TareaDto> GetAsync(int tareaId, int usuarioId);
    Task<TareaDto> CreateAsync(int proyectoId, int usuarioId, TareaCreateDto dto);
    Task<TareaDto> UpdateAsync(int tareaId, int usuarioId, TareaUpdateDto dto);
    Task<TareaDto> CambiarEstadoAsync(int tareaId, int usuarioId, CambiarEstadoDto dto);
    Task DeleteAsync(int tareaId, int usuarioId);
}

public class TareaService : ITareaService
{
    private readonly IRepository<Tarea> _tareas;
    private readonly IRepository<MiembroProyecto> _miembros;
    private readonly IProjectAccessService _access;
    private readonly ILogger<TareaService> _logger;

    public TareaService(
        IRepository<Tarea> tareas,
        IRepository<MiembroProyecto> miembros,
        IProjectAccessService access,
        ILogger<TareaService> logger)
    {
        _tareas = tareas;
        _miembros = miembros;
        _access = access;
        _logger = logger;
    }

    public async Task<PagedResult<TareaDto>> ListAsync(int proyectoId, int usuarioId, EstadoTarea? estado, PrioridadTarea? prioridad, int? asignadoAId, int page, int pageSize)
    {
        await _access.RequireAccessAsync(proyectoId, usuarioId);

        page = page < 1 ? 1 : page;
        pageSize = pageSize is < 1 or > 100 ? 20 : pageSize;

        var query = _tareas.Query(tracking: false).Where(t => t.ProyectoId == proyectoId);
        if (estado.HasValue) query = query.Where(t => t.Estado == estado.Value);
        if (prioridad.HasValue) query = query.Where(t => t.Prioridad == prioridad.Value);
        if (asignadoAId.HasValue) query = query.Where(t => t.AsignadoAId == asignadoAId.Value);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(t => t.Prioridad).ThenBy(t => t.FechaVencimiento)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(Projection)
            .ToListAsync();

        return new PagedResult<TareaDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalItems = total
        };
    }

    public async Task<TareaDto> GetAsync(int tareaId, int usuarioId)
    {
        var tarea = await GetTareaOr404(tareaId);
        await _access.RequireAccessAsync(tarea.ProyectoId, usuarioId);
        // Se reproyecta desde la BD para calcular conteos de comentarios/adjuntos.
        return await _tareas.Query(tracking: false)
            .Where(t => t.Id == tareaId)
            .Select(Projection)
            .FirstAsync();
    }

    public async Task<TareaDto> CreateAsync(int proyectoId, int usuarioId, TareaCreateDto dto)
    {
        await _access.RequireRolAsync(proyectoId, usuarioId, RolProyecto.Owner, RolProyecto.Editor);
        await ValidarAsignadoAsync(proyectoId, dto.AsignadoAId);

        var tarea = new Tarea
        {
            Titulo = dto.Titulo.Trim(),
            Descripcion = dto.Descripcion,
            Estado = dto.Estado,
            Prioridad = dto.Prioridad,
            FechaVencimiento = AsUtc(dto.FechaVencimiento),
            ProyectoId = proyectoId,
            AsignadoAId = dto.AsignadoAId
        };
        await _tareas.AddAsync(tarea);
        await _tareas.SaveChangesAsync();
        _logger.LogInformation("Tarea {Id} creada en proyecto {ProyectoId}", tarea.Id, proyectoId);

        return await GetAsync(tarea.Id, usuarioId);
    }

    public async Task<TareaDto> UpdateAsync(int tareaId, int usuarioId, TareaUpdateDto dto)
    {
        var tarea = await GetTareaOr404(tareaId);
        await _access.RequireRolAsync(tarea.ProyectoId, usuarioId, RolProyecto.Owner, RolProyecto.Editor);
        await ValidarAsignadoAsync(tarea.ProyectoId, dto.AsignadoAId);

        tarea.Titulo = dto.Titulo.Trim();
        tarea.Descripcion = dto.Descripcion;
        tarea.Estado = dto.Estado;
        tarea.Prioridad = dto.Prioridad;
        tarea.FechaVencimiento = AsUtc(dto.FechaVencimiento);
        tarea.AsignadoAId = dto.AsignadoAId;
        _tareas.Update(tarea);
        await _tareas.SaveChangesAsync();

        return await GetAsync(tareaId, usuarioId);
    }

    public async Task<TareaDto> CambiarEstadoAsync(int tareaId, int usuarioId, CambiarEstadoDto dto)
    {
        var tarea = await GetTareaOr404(tareaId);
        await _access.RequireRolAsync(tarea.ProyectoId, usuarioId, RolProyecto.Owner, RolProyecto.Editor);

        tarea.Estado = dto.Estado;
        _tareas.Update(tarea);
        await _tareas.SaveChangesAsync();

        return await GetAsync(tareaId, usuarioId);
    }

    public async Task DeleteAsync(int tareaId, int usuarioId)
    {
        var tarea = await GetTareaOr404(tareaId);
        await _access.RequireRolAsync(tarea.ProyectoId, usuarioId, RolProyecto.Owner, RolProyecto.Editor);

        _tareas.Remove(tarea);
        await _tareas.SaveChangesAsync();
        _logger.LogInformation("Tarea {Id} eliminada", tareaId);
    }

    private async Task<Tarea> GetTareaOr404(int tareaId)
    {
        var tarea = await _tareas.Query().FirstOrDefaultAsync(t => t.Id == tareaId);
        return tarea ?? throw ApiException.NotFound("La tarea no existe.");
    }

    private async Task ValidarAsignadoAsync(int proyectoId, int? asignadoAId)
    {
        if (asignadoAId is null) return;
        var esMiembro = await _miembros.AnyAsync(m => m.ProyectoId == proyectoId && m.UsuarioId == asignadoAId.Value);
        if (!esMiembro)
            throw ApiException.BadRequest("El usuario asignado no es miembro del proyecto.");
    }

    // La columna es "timestamp with time zone" (Npgsql exige Kind=Utc). El JSON del cliente
    // puede llegar deserializado con Kind=Unspecified si no trae offset; se normaliza a Utc.
    private static DateTime? AsUtc(DateTime? value) =>
        value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : null;

    // Expresión de proyección reutilizable; EF Core la traduce a SQL (joins y subconsultas de conteo).
    private static readonly Expression<Func<Tarea, TareaDto>> Projection = t => new TareaDto
    {
        Id = t.Id,
        Titulo = t.Titulo,
        Descripcion = t.Descripcion,
        Estado = t.Estado,
        Prioridad = t.Prioridad,
        FechaVencimiento = t.FechaVencimiento,
        ProyectoId = t.ProyectoId,
        AsignadoAId = t.AsignadoAId,
        AsignadoANombre = t.AsignadoA != null ? t.AsignadoA.Nombre : null,
        TotalComentarios = t.Comentarios.Count,
        TotalAdjuntos = t.Adjuntos.Count
    };
}
