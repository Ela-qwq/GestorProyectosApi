using System.ComponentModel.DataAnnotations;
using GestorProyectosAPI.Models;

namespace GestorProyectosAPI.DTOs;

public class TareaCreateDto
{
    [Required, StringLength(200, MinimumLength = 2)]
    public string Titulo { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Descripcion { get; set; }

    [EnumDataType(typeof(EstadoTarea))]
    public EstadoTarea Estado { get; set; } = EstadoTarea.ToDo;

    [EnumDataType(typeof(PrioridadTarea))]
    public PrioridadTarea Prioridad { get; set; } = PrioridadTarea.Media;

    public DateTime? FechaVencimiento { get; set; }

    public int? AsignadoAId { get; set; }
}

public class TareaUpdateDto
{
    [Required, StringLength(200, MinimumLength = 2)]
    public string Titulo { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Descripcion { get; set; }

    [EnumDataType(typeof(EstadoTarea))]
    public EstadoTarea Estado { get; set; }

    [EnumDataType(typeof(PrioridadTarea))]
    public PrioridadTarea Prioridad { get; set; }

    public DateTime? FechaVencimiento { get; set; }

    public int? AsignadoAId { get; set; }
}

public class CambiarEstadoDto
{
    [Required, EnumDataType(typeof(EstadoTarea))]
    public EstadoTarea Estado { get; set; }
}

public class TareaDto
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Descripcion { get; set; }
    public EstadoTarea Estado { get; set; }
    public PrioridadTarea Prioridad { get; set; }
    public DateTime? FechaVencimiento { get; set; }
    public int ProyectoId { get; set; }
    public int? AsignadoAId { get; set; }
    public string? AsignadoANombre { get; set; }
    public int TotalComentarios { get; set; }
    public int TotalAdjuntos { get; set; }
}
