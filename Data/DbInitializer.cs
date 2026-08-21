using GestorProyectosAPI.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GestorProyectosAPI.Data;

public static class DbInitializer
{
    // Aplica migraciones pendientes y siembra datos de prueba si la BD está vacía.
    public static async Task InitializeAsync(AppDbContext db)
    {
        await db.Database.MigrateAsync();

        if (await db.Usuarios.AnyAsync())
            return; // Ya hay datos, no volver a sembrar.

        var hasher = new PasswordHasher<Usuario>();

        var ana = new Usuario { Nombre = "Ana García", Email = "ana@demo.com", FechaRegistro = DateTime.UtcNow };
        ana.PasswordHash = hasher.HashPassword(ana, "Password123!");

        var luis = new Usuario { Nombre = "Luis Pérez", Email = "luis@demo.com", FechaRegistro = DateTime.UtcNow };
        luis.PasswordHash = hasher.HashPassword(luis, "Password123!");

        db.Usuarios.AddRange(ana, luis);
        await db.SaveChangesAsync();

        var proyWeb = new Proyecto
        {
            Nombre = "Rediseño Sitio Web",
            Descripcion = "Migrar el sitio corporativo a React.",
            Color = "#4f46e5",
            PropietarioId = ana.Id,
            FechaCreacion = DateTime.UtcNow
        };
        var proyApp = new Proyecto
        {
            Nombre = "App Móvil",
            Descripcion = "MVP de la aplicación móvil interna.",
            Color = "#059669",
            PropietarioId = ana.Id,
            FechaCreacion = DateTime.UtcNow
        };
        db.Proyectos.AddRange(proyWeb, proyApp);
        await db.SaveChangesAsync();

        // Membresías: el propietario queda como Owner; Luis colabora.
        db.MiembrosProyecto.AddRange(
            new MiembroProyecto { ProyectoId = proyWeb.Id, UsuarioId = ana.Id, Rol = RolProyecto.Owner },
            new MiembroProyecto { ProyectoId = proyWeb.Id, UsuarioId = luis.Id, Rol = RolProyecto.Editor },
            new MiembroProyecto { ProyectoId = proyApp.Id, UsuarioId = ana.Id, Rol = RolProyecto.Owner },
            new MiembroProyecto { ProyectoId = proyApp.Id, UsuarioId = luis.Id, Rol = RolProyecto.Viewer }
        );
        await db.SaveChangesAsync();

        db.Tareas.AddRange(
            new Tarea { Titulo = "Definir wireframes", Descripcion = "Bocetos de las páginas principales.", Estado = EstadoTarea.Done, Prioridad = PrioridadTarea.Alta, ProyectoId = proyWeb.Id, AsignadoAId = ana.Id, FechaVencimiento = DateTime.UtcNow.AddDays(-2) },
            new Tarea { Titulo = "Configurar proyecto React", Descripcion = "Vite + React Router.", Estado = EstadoTarea.InProgress, Prioridad = PrioridadTarea.Media, ProyectoId = proyWeb.Id, AsignadoAId = luis.Id, FechaVencimiento = DateTime.UtcNow.AddDays(3) },
            new Tarea { Titulo = "Integrar API de autenticación", Descripcion = "Login con JWT.", Estado = EstadoTarea.ToDo, Prioridad = PrioridadTarea.Alta, ProyectoId = proyWeb.Id, AsignadoAId = null, FechaVencimiento = DateTime.UtcNow.AddDays(7) },
            new Tarea { Titulo = "Diseñar pantalla de inicio", Descripcion = "Prototipo en Figma.", Estado = EstadoTarea.ToDo, Prioridad = PrioridadTarea.Baja, ProyectoId = proyApp.Id, AsignadoAId = luis.Id, FechaVencimiento = DateTime.UtcNow.AddDays(5) },
            new Tarea { Titulo = "Configurar CI/CD", Descripcion = "Pipeline de despliegue automático.", Estado = EstadoTarea.InProgress, Prioridad = PrioridadTarea.Media, ProyectoId = proyApp.Id, AsignadoAId = ana.Id, FechaVencimiento = DateTime.UtcNow.AddDays(10) }
        );
        await db.SaveChangesAsync();
    }
}
