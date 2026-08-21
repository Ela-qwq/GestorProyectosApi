namespace GestorProyectosAPI.Models;

// Tabla intermedia para colaboración (clave compuesta ProyectoId + UsuarioId)
public class MiembroProyecto
{
    public int ProyectoId { get; set; }
    public Proyecto Proyecto { get; set; } = null!;

    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public RolProyecto Rol { get; set; } = RolProyecto.Viewer;
}
