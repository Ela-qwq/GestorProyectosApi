namespace GestorProyectosAPI.Services;

// Enlazado desde la sección "Jwt" de la configuración / variables de entorno.
public class JwtOptions
{
    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "GestorProyectosAPI";
    public string Audience { get; set; } = "GestorProyectosSPA";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
}
