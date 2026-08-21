namespace GestorProyectosAPI.Models;

public class RefreshToken
{
    public int Id { get; set; }
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiraEn { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public bool Revocado { get; set; }

    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public bool EstaActivo => !Revocado && DateTime.UtcNow < ExpiraEn;
}
