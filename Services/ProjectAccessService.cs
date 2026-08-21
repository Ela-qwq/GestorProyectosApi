using GestorProyectosAPI.Common;
using GestorProyectosAPI.Models;
using GestorProyectosAPI.Repositories;
using Microsoft.EntityFrameworkCore;

namespace GestorProyectosAPI.Services;

// Centraliza la autorización contextual al proyecto (ownership + rol).
public interface IProjectAccessService
{
    Task<RolProyecto?> GetRolAsync(int proyectoId, int usuarioId);
    Task<RolProyecto> RequireAccessAsync(int proyectoId, int usuarioId);
    Task<RolProyecto> RequireRolAsync(int proyectoId, int usuarioId, params RolProyecto[] permitidos);
}

public class ProjectAccessService : IProjectAccessService
{
    private readonly IRepository<MiembroProyecto> _miembros;
    private readonly IRepository<Proyecto> _proyectos;
    private readonly ILogger<ProjectAccessService> _logger;

    public ProjectAccessService(
        IRepository<MiembroProyecto> miembros,
        IRepository<Proyecto> proyectos,
        ILogger<ProjectAccessService> logger)
    {
        _miembros = miembros;
        _proyectos = proyectos;
        _logger = logger;
    }

    public async Task<RolProyecto?> GetRolAsync(int proyectoId, int usuarioId)
    {
        var membresia = await _miembros.Query(tracking: false)
            .FirstOrDefaultAsync(m => m.ProyectoId == proyectoId && m.UsuarioId == usuarioId);
        if (membresia is not null)
            return membresia.Rol;

        // Respaldo: el propietario siempre tiene rol Owner aunque falte la fila intermedia.
        var esPropietario = await _proyectos.AnyAsync(p => p.Id == proyectoId && p.PropietarioId == usuarioId);
        return esPropietario ? RolProyecto.Owner : (RolProyecto?)null;
    }

    public async Task<RolProyecto> RequireAccessAsync(int proyectoId, int usuarioId)
    {
        // Distingue 404 (no existe) de 403 (existe pero sin acceso) para no filtrar existencia.
        if (!await _proyectos.AnyAsync(p => p.Id == proyectoId))
            throw ApiException.NotFound("El proyecto no existe.");

        var rol = await GetRolAsync(proyectoId, usuarioId);
        if (rol is null)
        {
            _logger.LogWarning("Acceso denegado: usuario {UsuarioId} sin membresía en proyecto {ProyectoId}", usuarioId, proyectoId);
            throw ApiException.Forbidden("No tienes acceso a este proyecto.");
        }
        return rol.Value;
    }

    public async Task<RolProyecto> RequireRolAsync(int proyectoId, int usuarioId, params RolProyecto[] permitidos)
    {
        var rol = await RequireAccessAsync(proyectoId, usuarioId);
        if (permitidos.Length > 0 && !permitidos.Contains(rol))
        {
            _logger.LogWarning("Acceso denegado: usuario {UsuarioId} con rol {Rol} intentó una acción restringida en proyecto {ProyectoId}", usuarioId, rol, proyectoId);
            throw ApiException.Forbidden($"Tu rol ({rol}) no permite esta acción.");
        }
        return rol;
    }
}
