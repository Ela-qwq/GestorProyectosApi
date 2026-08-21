using System.Text;
using System.Text.Json.Serialization;
using GestorProyectosAPI.Data;
using GestorProyectosAPI.Middleware;
using GestorProyectosAPI.Models;
using GestorProyectosAPI.Repositories;
using GestorProyectosAPI.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// En proveedores como Render el puerto se recibe por la variable de entorno PORT.
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// Configuración

var connectionString = NormalizeConnectionString(
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'DefaultConnection'."));

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()
    ?? throw new InvalidOperationException("Falta la sección de configuración 'Jwt'.");
if (string.IsNullOrWhiteSpace(jwt.Key) || jwt.Key.Length < 32)
    throw new InvalidOperationException("La clave JWT (Jwt:Key) debe tener al menos 32 caracteres.");

var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();

// Servicios

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Gestor de Proyectos API", Version = "v1" });

    // Botón "Authorize" para probar endpoints con JWT.
    var scheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Introduce el access token JWT (sin la palabra 'Bearer').",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    c.AddSecurityDefinition("Bearer", scheme);
    c.AddSecurityRequirement(new OpenApiSecurityRequirement { { scheme, Array.Empty<string>() } });
});

// Autenticación JWT Bearer
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization();

// CORS restrictivo: solo los orígenes configurados (el SPA).
builder.Services.AddCors(options =>
{
    options.AddPolicy("SpaCors", policy =>
    {
        if (corsOrigins.Length > 0)
            policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod();
    });
});

builder.Services.AddHealthChecks();

// Inyección de dependencias: repositorios y servicios
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IProjectAccessService, ProjectAccessService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IProyectoService, ProyectoService>();
builder.Services.AddScoped<ITareaService, TareaService>();
builder.Services.AddScoped<IComentarioService, ComentarioService>();
builder.Services.AddScoped<IAdjuntoService, AdjuntoService>();

var app = builder.Build();

// Migraciones + datos semilla al iniciar

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        await DbInitializer.InitializeAsync(db);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error al inicializar la base de datos.");
    }
}

// Pipeline HTTP
app.UseMiddleware<ExceptionMiddleware>();

app.UseStatusCodePages(async statusCodeContext =>
    await ExceptionMiddleware.WriteProblemAsync(statusCodeContext.HttpContext, statusCodeContext.HttpContext.Response.StatusCode));

// Swagger disponible también en producción (las URLs van en el README).
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Gestor de Proyectos API v1");
    // Mantiene Swagger legible si el navegador tiene activado el modo oscuro forzado.
    c.HeadContent = """
        <meta name="color-scheme" content="light">
        <style>
            :root, html, body { color-scheme: light; background: #fff !important; }
            body, #swagger-ui, .swagger-ui, .swagger-ui .wrapper,
            .swagger-ui .information-container, .swagger-ui .scheme-container,
            .swagger-ui .opblock-tag-section, .swagger-ui .opblock-tag-section > div {
                background: #fff !important;
                color: #3b4151 !important;
            }
            .swagger-ui .info .title,
            .swagger-ui .opblock-tag,
            .swagger-ui .opblock-summary-description,
            .swagger-ui label,
            .swagger-ui p,
            .swagger-ui table thead tr td,
            .swagger-ui table thead tr th { color: #3b4151 !important; }
        </style>
        """;
});

app.UseCors("SpaCors");
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Render entrega la cadena de conexión de su Postgres administrado como URI
// (postgres://usuario:pass@host:puerto/db). Npgsql espera formato clave=valor,
// así que la convertimos automáticamente si detectamos ese formato. Si ya viene
// en formato clave=valor (uso local u otro proveedor), se deja tal cual.
static string NormalizeConnectionString(string raw)
{
    if (!raw.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
        !raw.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
    {
        return raw;
    }

    var uri = new Uri(raw);
    var userInfo = uri.UserInfo.Split(':', 2);

    var csb = new Npgsql.NpgsqlConnectionStringBuilder
    {
        Host = uri.Host,
        Port = uri.Port > 0 ? uri.Port : 5432,
        Database = uri.AbsolutePath.TrimStart('/'),
        Username = Uri.UnescapeDataString(userInfo[0]),
        Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "",
        SslMode = Npgsql.SslMode.Require
    };
    return csb.ConnectionString;
}
