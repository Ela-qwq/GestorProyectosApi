namespace GestorProyectosAPI.Common;

// Excepción de dominio que el middleware traduce a ProblemDetails (RFC 7807).
public class ApiException : Exception
{
    public int StatusCode { get; }

    public ApiException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }

    public static ApiException NotFound(string msg = "Recurso no encontrado.") => new(404, msg);
    public static ApiException Forbidden(string msg = "No tienes permiso para esta acción.") => new(403, msg);
    public static ApiException BadRequest(string msg) => new(400, msg);
    public static ApiException Conflict(string msg) => new(409, msg);
    public static ApiException Unauthorized(string msg = "Credenciales inválidas.") => new(401, msg);
}
