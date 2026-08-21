using System.ComponentModel.DataAnnotations;

namespace GestorProyectosAPI.DTOs;

public class ComentarioCreateDto
{
    [Required, StringLength(2000, MinimumLength = 1)]
    public string Contenido { get; set; } = string.Empty;
}

public class ComentarioUpdateDto
{
    [Required, StringLength(2000, MinimumLength = 1)]
    public string Contenido { get; set; } = string.Empty;
}

public class ComentarioDto
{
    public int Id { get; set; }
    public string Contenido { get; set; } = string.Empty;
    public DateTime FechaCreacion { get; set; }
    public int TareaId { get; set; }
    public int UsuarioId { get; set; }
    public string UsuarioNombre { get; set; } = string.Empty;
}
