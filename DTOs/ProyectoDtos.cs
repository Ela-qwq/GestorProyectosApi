using System.ComponentModel.DataAnnotations;
using GestorProyectosAPI.Models;

namespace GestorProyectosAPI.DTOs;

public class ProyectoCreateDto
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Descripcion { get; set; }

    [StringLength(20)]
    public string? Color { get; set; }
}

public class ProyectoUpdateDto
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(1000)]
    public string? Descripcion { get; set; }

    [StringLength(20)]
    public string? Color { get; set; }
}

public class ProyectoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public string? Color { get; set; }
    public DateTime FechaCreacion { get; set; }
    public int PropietarioId { get; set; }
    public string PropietarioNombre { get; set; } = string.Empty;
    public RolProyecto RolActual { get; set; }   // rol del usuario autenticado en este proyecto
    public int TotalTareas { get; set; }
    public int TareasCompletadas { get; set; }
    public int TotalMiembros { get; set; }
}

public class MiembroDto
{
    public int UsuarioId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public RolProyecto Rol { get; set; }
}

public class InvitarMiembroDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, EnumDataType(typeof(RolProyecto))]
    public RolProyecto Rol { get; set; } = RolProyecto.Viewer;
}

public class CambiarRolDto
{
    [Required, EnumDataType(typeof(RolProyecto))]
    public RolProyecto Rol { get; set; }
}
