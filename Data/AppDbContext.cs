using GestorProyectosAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace GestorProyectosAPI.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Proyecto> Proyectos => Set<Proyecto>();
    public DbSet<MiembroProyecto> MiembrosProyecto => Set<MiembroProyecto>();
    public DbSet<Tarea> Tareas => Set<Tarea>();
    public DbSet<Comentario> Comentarios => Set<Comentario>();
    public DbSet<Adjunto> Adjuntos => Set<Adjunto>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // ---------- Usuario ----------
        b.Entity<Usuario>(e =>
        {
            e.Property(u => u.Nombre).IsRequired().HasMaxLength(120);
            e.Property(u => u.Email).IsRequired().HasMaxLength(200);
            e.Property(u => u.PasswordHash).IsRequired();
            e.HasIndex(u => u.Email).IsUnique();
        });

        // ---------- Proyecto ----------
        b.Entity<Proyecto>(e =>
        {
            e.Property(p => p.Nombre).IsRequired().HasMaxLength(150);
            e.Property(p => p.Descripcion).HasMaxLength(1000);
            e.Property(p => p.Color).HasMaxLength(20);

            e.HasOne(p => p.Propietario)
             .WithMany(u => u.ProyectosPropios)
             .HasForeignKey(p => p.PropietarioId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ---------- MiembroProyecto (tabla intermedia, clave compuesta) ----------
        b.Entity<MiembroProyecto>(e =>
        {
            e.HasKey(m => new { m.ProyectoId, m.UsuarioId });
            e.Property(m => m.Rol).HasConversion<string>().HasMaxLength(20);

            e.HasOne(m => m.Proyecto)
             .WithMany(p => p.Miembros)
             .HasForeignKey(m => m.ProyectoId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(m => m.Usuario)
             .WithMany(u => u.Membresias)
             .HasForeignKey(m => m.UsuarioId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ---------- Tarea ----------
        b.Entity<Tarea>(e =>
        {
            e.Property(t => t.Titulo).IsRequired().HasMaxLength(200);
            e.Property(t => t.Descripcion).HasMaxLength(2000);
            e.Property(t => t.Estado).HasConversion<string>().HasMaxLength(20);
            e.Property(t => t.Prioridad).HasConversion<string>().HasMaxLength(20);

            // Regla: un proyecto no puede eliminarse si tiene tareas (se valida en el servicio).
            e.HasOne(t => t.Proyecto)
             .WithMany(p => p.Tareas)
             .HasForeignKey(t => t.ProyectoId)
             .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(t => t.AsignadoA)
             .WithMany(u => u.TareasAsignadas)
             .HasForeignKey(t => t.AsignadoAId)
             .OnDelete(DeleteBehavior.SetNull);
        });

        // ---------- Comentario ----------
        b.Entity<Comentario>(e =>
        {
            e.Property(c => c.Contenido).IsRequired().HasMaxLength(2000);

            e.HasOne(c => c.Tarea)
             .WithMany(t => t.Comentarios)
             .HasForeignKey(c => c.TareaId)
             .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(c => c.Usuario)
             .WithMany(u => u.Comentarios)
             .HasForeignKey(c => c.UsuarioId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        // ---------- Adjunto ----------
        b.Entity<Adjunto>(e =>
        {
            e.Property(a => a.NombreArchivo).IsRequired().HasMaxLength(260);
            e.Property(a => a.RutaRelativa).HasMaxLength(400);
            e.Property(a => a.ContentType).IsRequired().HasMaxLength(100);

            e.HasOne(a => a.Tarea)
             .WithMany(t => t.Adjuntos)
             .HasForeignKey(a => a.TareaId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ---------- RefreshToken ----------
        b.Entity<RefreshToken>(e =>
        {
            e.Property(r => r.Token).IsRequired().HasMaxLength(200);
            e.HasIndex(r => r.Token);

            e.HasOne(r => r.Usuario)
             .WithMany(u => u.RefreshTokens)
             .HasForeignKey(r => r.UsuarioId)
             .OnDelete(DeleteBehavior.Cascade);

            e.Ignore(r => r.EstaActivo);
        });

        // Postgres por defecto mapea DateTime a "timestamp with time zone" (exige Kind=Utc).
        // Se fuerza "timestamp without time zone" para igualar el comportamiento naive de
        // datetime2 en SQL Server y evitar fallos con fechas que llegan del cliente sin Kind.
        foreach (var property in b.Model.GetEntityTypes().SelectMany(t => t.GetProperties()))
        {
            if (property.ClrType == typeof(DateTime) || property.ClrType == typeof(DateTime?))
                property.SetColumnType("timestamp without time zone");
        }
    }
}
