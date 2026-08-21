using GestorProyectosAPI.Common;
using GestorProyectosAPI.DTOs;
using GestorProyectosAPI.Models;
using GestorProyectosAPI.Repositories;
using Microsoft.EntityFrameworkCore;

namespace GestorProyectosAPI.Services;

public interface IProyectoService
{
    Task<IEnumerable<ProyectoDto>> ListAsync(int usuarioId);
    Task<ProyectoDto> GetAsync(int proyectoId, int usuarioId);
    Task<ProyectoDto> CreateAsync(int usuarioId, ProyectoCreateDto dto);
    Task<ProyectoDto> UpdateAsync(int proyectoId, int usuarioId, ProyectoUpdateDto dto);
    Task DeleteAsync(int proyectoId, int usuarioId);

    Task<IEnumerable<MiembroDto>> ListMiembrosAsync(int proyectoId, int usuarioId);
    Task<MiembroDto> InvitarMiembroAsync(int proyectoId, int usuarioId, InvitarMiembroDto dto);
    Task<MiembroDto> CambiarRolAsync(int proyectoId, int usuarioId, int targetUserId, CambiarRolDto dto);
    Task RemoverMiembroAsync(int proyectoId, int usuarioId, int targetUserId);
}

public class ProyectoService : IProyectoService
{
    private readonly IRepository<Proyecto> _proyectos;
    private readonly IRepository<MiembroProyecto> _miembros;
    private readonly IRepository<Usuario> _usuarios;
    private readonly IRepository<Tarea> _tareas;
    private readonly IProjectAccessService _access;
    private readonly ILogger<ProyectoService> _logger;

    public ProyectoService(
        IRepository<Proyecto> proyectos,
        IRepository<MiembroProyecto> miembros,
        IRepository<Usuario> usuarios,
        IRepository<Tarea> tareas,
        IProjectAccessService access,
        ILogger<ProyectoService> logger)
    {
        _proyectos = proyectos;
        _miembros = miembros;
        _usuarios = usuarios;
        _tareas = tareas;
        _access = access;
        _logger = logger;
    }

    public async Task<IEnumerable<ProyectoDto>> ListAsync(int usuarioId)
    {
        // Proyectos donde el usuario es propietario o miembro.
        var idsMiembro = _miembros.Query(tracking: false)
            .Where(m => m.UsuarioId == usuarioId)
            .Select(m => m.ProyectoId);

        var proyectos = await _proyectos.Query(tracking: false)
            .Where(p => p.PropietarioId == usuarioId || idsMiembro.Contains(p.Id))
            .Include(p => p.Propietario)
            .OrderByDescending(p => p.FechaCreacion)
            .ToListAsync();

        if (proyectos.Count == 0)
            return [];

        var proyectoIds = proyectos.Select(p => p.Id).ToList();

        // Una sola consulta para los roles del usuario y una para los conteos, en vez de N por proyecto.
        var rolesPorProyecto = await _miembros.Query(tracking: false)
            .Where(m => m.UsuarioId == usuarioId && proyectoIds.Contains(m.ProyectoId))
            .ToDictionaryAsync(m => m.ProyectoId, m => m.Rol);

        var totalTareasPorProyecto = await _tareas.Query(tracking: false)
            .Where(t => proyectoIds.Contains(t.ProyectoId))
            .GroupBy(t => t.ProyectoId)
            .Select(g => new { ProyectoId = g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.ProyectoId, x => x.Total);

        var completadasPorProyecto = await _tareas.Query(tracking: false)
            .Where(t => proyectoIds.Contains(t.ProyectoId) && t.Estado == EstadoTarea.Done)
            .GroupBy(t => t.ProyectoId)
            .Select(g => new { ProyectoId = g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.ProyectoId, x => x.Total);

        var totalMiembrosPorProyecto = await _miembros.Query(tracking: false)
            .Where(m => proyectoIds.Contains(m.ProyectoId))
            .GroupBy(m => m.ProyectoId)
            .Select(g => new { ProyectoId = g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.ProyectoId, x => x.Total);

        return proyectos.Select(p =>
        {
            var rol = rolesPorProyecto.GetValueOrDefault(p.Id, p.PropietarioId == usuarioId ? RolProyecto.Owner : RolProyecto.Viewer);
            return new ProyectoDto
            {
                Id = p.Id,
                Nombre = p.Nombre,
                Descripcion = p.Descripcion,
                Color = p.Color,
                FechaCreacion = p.FechaCreacion,
                PropietarioId = p.PropietarioId,
                PropietarioNombre = p.Propietario?.Nombre ?? string.Empty,
                RolActual = rol,
                TotalTareas = totalTareasPorProyecto.GetValueOrDefault(p.Id, 0),
                TareasCompletadas = completadasPorProyecto.GetValueOrDefault(p.Id, 0),
                TotalMiembros = totalMiembrosPorProyecto.GetValueOrDefault(p.Id, 0)
            };
        }).ToList();
    }

    public async Task<ProyectoDto> GetAsync(int proyectoId, int usuarioId)
    {
        var rol = await _access.RequireAccessAsync(proyectoId, usuarioId);
        var p = await _proyectos.Query(tracking: false)
            .Include(x => x.Propietario)
            .FirstAsync(x => x.Id == proyectoId);
        return await MapAsync(p, rol);
    }

    public async Task<ProyectoDto> CreateAsync(int usuarioId, ProyectoCreateDto dto)
    {
        var proyecto = new Proyecto
        {
            Nombre = dto.Nombre.Trim(),
            Descripcion = dto.Descripcion,
            Color = dto.Color,
            PropietarioId = usuarioId,
            FechaCreacion = DateTime.UtcNow
        };
        await _proyectos.AddAsync(proyecto);
        await _proyectos.SaveChangesAsync();

        // El creador queda como Owner.
        await _miembros.AddAsync(new MiembroProyecto
        {
            ProyectoId = proyecto.Id,
            UsuarioId = usuarioId,
            Rol = RolProyecto.Owner
        });
        await _miembros.SaveChangesAsync();

        _logger.LogInformation("Proyecto {Id} creado por usuario {UsuarioId}", proyecto.Id, usuarioId);
        return await GetAsync(proyecto.Id, usuarioId);
    }

    public async Task<ProyectoDto> UpdateAsync(int proyectoId, int usuarioId, ProyectoUpdateDto dto)
    {
        await _access.RequireRolAsync(proyectoId, usuarioId, RolProyecto.Owner, RolProyecto.Editor);

        var proyecto = await _proyectos.GetByIdAsync(proyectoId)
            ?? throw ApiException.NotFound("El proyecto no existe.");

        proyecto.Nombre = dto.Nombre.Trim();
        proyecto.Descripcion = dto.Descripcion;
        proyecto.Color = dto.Color;
        _proyectos.Update(proyecto);
        await _proyectos.SaveChangesAsync();

        return await GetAsync(proyectoId, usuarioId);
    }

    public async Task DeleteAsync(int proyectoId, int usuarioId)
    {
        await _access.RequireRolAsync(proyectoId, usuarioId, RolProyecto.Owner);

        var proyecto = await _proyectos.GetByIdAsync(proyectoId)
            ?? throw ApiException.NotFound("El proyecto no existe.");

        if (await _tareas.AnyAsync(t => t.ProyectoId == proyectoId))
            throw ApiException.Conflict("No se puede eliminar el proyecto porque tiene tareas asociadas. Elimínalas primero.");

        // Elimina las membresías (cascade en BD) y el proyecto.
        _proyectos.Remove(proyecto);
        await _proyectos.SaveChangesAsync();
        _logger.LogInformation("Proyecto {Id} eliminado por usuario {UsuarioId}", proyectoId, usuarioId);
    }

    public async Task<IEnumerable<MiembroDto>> ListMiembrosAsync(int proyectoId, int usuarioId)
    {
        await _access.RequireAccessAsync(proyectoId, usuarioId);
        return await _miembros.Query(tracking: false)
            .Where(m => m.ProyectoId == proyectoId)
            .Include(m => m.Usuario)
            .Select(m => new MiembroDto
            {
                UsuarioId = m.UsuarioId,
                Nombre = m.Usuario.Nombre,
                Email = m.Usuario.Email,
                Rol = m.Rol
            })
            .ToListAsync();
    }

    public async Task<MiembroDto> InvitarMiembroAsync(int proyectoId, int usuarioId, InvitarMiembroDto dto)
    {
        await _access.RequireRolAsync(proyectoId, usuarioId, RolProyecto.Owner);

        var email = dto.Email.Trim().ToLowerInvariant();
        var invitado = await _usuarios.Query(tracking: false).FirstOrDefaultAsync(u => u.Email == email)
            ?? throw ApiException.NotFound("No existe un usuario con ese email.");

        if (await _miembros.AnyAsync(m => m.ProyectoId == proyectoId && m.UsuarioId == invitado.Id))
            throw ApiException.Conflict("El usuario ya es miembro del proyecto.");

        if (dto.Rol == RolProyecto.Owner)
            throw ApiException.BadRequest("No se puede invitar a un usuario como Owner.");

        await _miembros.AddAsync(new MiembroProyecto
        {
            ProyectoId = proyectoId,
            UsuarioId = invitado.Id,
            Rol = dto.Rol
        });
        await _miembros.SaveChangesAsync();

        return new MiembroDto { UsuarioId = invitado.Id, Nombre = invitado.Nombre, Email = invitado.Email, Rol = dto.Rol };
    }

    public async Task<MiembroDto> CambiarRolAsync(int proyectoId, int usuarioId, int targetUserId, CambiarRolDto dto)
    {
        await _access.RequireRolAsync(proyectoId, usuarioId, RolProyecto.Owner);

        var proyecto = await _proyectos.GetByIdAsync(proyectoId)
            ?? throw ApiException.NotFound("El proyecto no existe.");
        if (targetUserId == proyecto.PropietarioId)
            throw ApiException.BadRequest("No se puede cambiar el rol del propietario.");
        if (dto.Rol == RolProyecto.Owner)
            throw ApiException.BadRequest("No se puede asignar el rol Owner.");

        var membresia = await _miembros.Query()
            .Include(m => m.Usuario)
            .FirstOrDefaultAsync(m => m.ProyectoId == proyectoId && m.UsuarioId == targetUserId)
            ?? throw ApiException.NotFound("El usuario no es miembro del proyecto.");

        membresia.Rol = dto.Rol;
        _miembros.Update(membresia);
        await _miembros.SaveChangesAsync();

        return new MiembroDto { UsuarioId = targetUserId, Nombre = membresia.Usuario.Nombre, Email = membresia.Usuario.Email, Rol = dto.Rol };
    }

    public async Task RemoverMiembroAsync(int proyectoId, int usuarioId, int targetUserId)
    {
        await _access.RequireRolAsync(proyectoId, usuarioId, RolProyecto.Owner);

        var proyecto = await _proyectos.GetByIdAsync(proyectoId)
            ?? throw ApiException.NotFound("El proyecto no existe.");
        if (targetUserId == proyecto.PropietarioId)
            throw ApiException.BadRequest("No se puede remover al propietario del proyecto.");

        var membresia = await _miembros.Query()
            .FirstOrDefaultAsync(m => m.ProyectoId == proyectoId && m.UsuarioId == targetUserId)
            ?? throw ApiException.NotFound("El usuario no es miembro del proyecto.");

        _miembros.Remove(membresia);
        await _miembros.SaveChangesAsync();
    }

    private async Task<ProyectoDto> MapAsync(Proyecto p, RolProyecto rol)
    {
        var totalTareas = await _tareas.Query(tracking: false).CountAsync(t => t.ProyectoId == p.Id);
        var tareasCompletadas = await _tareas.Query(tracking: false).CountAsync(t => t.ProyectoId == p.Id && t.Estado == EstadoTarea.Done);
        var totalMiembros = await _miembros.Query(tracking: false).CountAsync(m => m.ProyectoId == p.Id);
        return new ProyectoDto
        {
            Id = p.Id,
            Nombre = p.Nombre,
            Descripcion = p.Descripcion,
            Color = p.Color,
            FechaCreacion = p.FechaCreacion,
            PropietarioId = p.PropietarioId,
            PropietarioNombre = p.Propietario?.Nombre ?? string.Empty,
            RolActual = rol,
            TotalTareas = totalTareas,
            TareasCompletadas = tareasCompletadas,
            TotalMiembros = totalMiembros
        };
    }
}
