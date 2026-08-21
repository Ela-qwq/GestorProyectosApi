using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace GestorProyectosAPI.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    // Id del usuario autenticado, tomado del claim del JWT.
    protected int CurrentUserId =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? throw new InvalidOperationException("No se encontró el identificador del usuario en el token."));
}
