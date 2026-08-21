using System.Text.Json;
using GestorProyectosAPI.Common;
using Microsoft.AspNetCore.Mvc;

namespace GestorProyectosAPI.Middleware;

// Middleware global: convierte excepciones en respuestas ProblemDetails (RFC 7807).
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ApiException ex)
        {
            _logger.LogWarning(ex, "Error de dominio ({Status}): {Message}", ex.StatusCode, ex.Message);
            await WriteProblem(context, ex.StatusCode, TituloPara(ex.StatusCode), ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error no controlado");
            await WriteProblem(context, StatusCodes.Status500InternalServerError,
                "Error interno del servidor", "Ocurrió un error inesperado. Inténtalo más tarde.");
        }
    }

    private static async Task WriteProblem(HttpContext context, int status, string title, string detail)
    {
        if (context.Response.HasStarted) return;

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path,
            Type = $"https://httpstatuses.com/{status}"
        };

        context.Response.Clear();
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";

        var json = JsonSerializer.Serialize(problem, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });
        await context.Response.WriteAsync(json);
    }

    private static string TituloPara(int status) => status switch
    {
        400 => "Solicitud inválida",
        401 => "No autenticado",
        403 => "Prohibido",
        404 => "No encontrado",
        409 => "Conflicto",
        _ => "Error"
    };
}
