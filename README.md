# Gestor de Proyectos y Tareas — API (Backend)

API REST construida con **ASP.NET Core 8 + Entity Framework Core (Code First) + PostgreSQL**, con autenticación **JWT (access + refresh token)**, autorización por **ownership y rol dentro de cada proyecto**, documentación **Swagger** y manejo de errores con **ProblemDetails (RFC 7807)**.

Este repositorio contiene únicamente el **backend**. El cliente React (SPA) va en un repositorio aparte.

---

## 🔗 URLs públicas (completar tras el despliegue)

| Recurso | URL |
|---|---|
| API (base) | `https://TU-API.onrender.com` |
| Swagger | `https://TU-API.onrender.com/swagger` |
| Health check | `https://TU-API.onrender.com/health` |
| SPA (React) | `https://TU-SPA.vercel.app` |

---

## 🧱 Stack

- .NET 8 (ASP.NET Core Web API)
- Entity Framework Core 8 (Code First + migraciones)
- PostgreSQL (contenedor local en desarrollo · Render PostgreSQL en producción) vía Npgsql
- JWT Bearer + refresh tokens almacenados en BD
- Swashbuckle (Swagger) con botón **Authorize**
- Arquitectura en capas: **Controllers → Services → Repositories → Data (EF Core)**

## 📂 Estructura

```
Controllers/    Endpoints REST (versionados /api/v1)
Services/       Lógica de negocio, autorización, JWT
Repositories/   Acceso a datos genérico sobre EF Core
Data/           DbContext, migraciones y datos semilla
Models/         Entidades EF Core
DTOs/           Objetos de entrada/salida (nunca se exponen entidades)
Middleware/     Manejo global de errores (ProblemDetails)
Common/         Excepción de dominio (ApiException)
```

---

## ▶️ Ejecutar en local

### Requisitos
- .NET SDK 8+
- PostgreSQL local. La forma más simple es con Docker (`docker compose up -d`, usa el `docker-compose.yml` del repo); si no tienes Docker, instala PostgreSQL directamente y crea una base `GestorProyectosDb`.
- Herramienta EF Core: `dotnet tool install --global dotnet-ef`

### Pasos
```bash
# 1. Levantar PostgreSQL local (si usas Docker)
docker compose up -d

# 2. Restaurar y compilar
dotnet restore
dotnet build

# 3. (Opcional) Aplicar migraciones manualmente.
#    Nota: la app también aplica migraciones y siembra datos al arrancar.
dotnet ef database update

# 4. Ejecutar
dotnet run
```

La API queda en `http://localhost:5285` (y `https://localhost:7019`).
Swagger: `http://localhost:5285/swagger`.

La cadena de conexión y la clave JWT de **desarrollo** están en `appsettings.Development.json`.

### 👤 Usuarios de prueba (datos semilla)

| Email | Contraseña | Rol en proyectos semilla |
|---|---|---|
| `ana@demo.com` | `Password123!` | Owner |
| `luis@demo.com` | `Password123!` | Editor / Viewer |

Se crean automáticamente 2 usuarios, 2 proyectos y 5 tareas la primera vez que arranca con la BD vacía.

---

## 🔐 Autenticación

1. `POST /api/v1/auth/login` → devuelve `accessToken` (corto) + `refreshToken` (largo, guardado en BD).
2. Enviar el access token en cada petición: `Authorization: Bearer <accessToken>`.
3. Cuando expira, `POST /api/v1/auth/refresh` con el `refreshToken` → nuevos tokens (rotación: el refresh usado se revoca).
4. `POST /api/v1/auth/logout` revoca el refresh token.

En Swagger usa el botón **Authorize** y pega solo el `accessToken` (sin escribir "Bearer").

## 📚 Endpoints principales

| Método | Ruta | Descripción | Acceso |
|---|---|---|---|
| POST | `/api/v1/auth/register` | Registro | Público |
| POST | `/api/v1/auth/login` | Login | Público |
| POST | `/api/v1/auth/refresh` | Renovar token | Público |
| POST | `/api/v1/auth/logout` | Cerrar sesión | Público |
| GET | `/api/v1/usuarios/me` | Perfil | Autenticado |
| GET | `/api/v1/proyectos` | Listar proyectos propios/compartidos | Autenticado |
| GET | `/api/v1/proyectos/{id}` | Detalle | Con acceso |
| POST | `/api/v1/proyectos` | Crear (creador = Owner) | Autenticado |
| PUT | `/api/v1/proyectos/{id}` | Modificar | Owner/Editor |
| DELETE | `/api/v1/proyectos/{id}` | Eliminar (sin tareas) | Owner |
| GET | `/api/v1/proyectos/{id}/miembros` | Listar miembros | Con acceso |
| POST | `/api/v1/proyectos/{id}/miembros` | Invitar por email | Owner |
| PUT | `/api/v1/proyectos/{id}/miembros/{userId}` | Cambiar rol | Owner |
| DELETE | `/api/v1/proyectos/{id}/miembros/{userId}` | Remover miembro | Owner |
| GET | `/api/v1/proyectos/{projectId}/tareas` | Listar (paginado + filtros `estado`, `prioridad`, `asignadoAId`, `page`, `pageSize`) | Con acceso |
| POST | `/api/v1/proyectos/{projectId}/tareas` | Crear tarea | Owner/Editor |
| GET | `/api/v1/tareas/{id}` | Detalle | Con acceso |
| PUT | `/api/v1/tareas/{id}` | Modificar | Owner/Editor |
| PATCH | `/api/v1/tareas/{id}/estado` | Cambiar estado (Kanban) | Owner/Editor |
| DELETE | `/api/v1/tareas/{id}` | Eliminar | Owner/Editor |
| GET | `/api/v1/tareas/{id}/comentarios` | Listar comentarios | Con acceso |
| POST | `/api/v1/tareas/{id}/comentarios` | Comentar | Owner/Editor |
| DELETE | `/api/v1/comentarios/{id}` | Eliminar comentario | Solo autor |
| GET | `/api/v1/tareas/{id}/adjuntos` | Listar adjuntos | Con acceso |
| POST | `/api/v1/tareas/{id}/adjuntos` | Subir archivo (multipart, ≤5 MB, imagen/PDF) | Owner/Editor |
| GET | `/api/v1/adjuntos/{id}` | Descargar | Con acceso |
| DELETE | `/api/v1/adjuntos/{id}` | Eliminar adjunto | Owner/Editor |
| GET | `/health` | Health check | Público |

---

## 🔧 Variables de entorno (producción)

Nunca subir secretos al repo. En producción se configuran así (nombres con doble guion bajo para secciones anidadas):

| Variable | Ejemplo | Descripción |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | `Host=...;Port=5432;Database=...;Username=...;Password=...` (o la URI `postgres://...` que da Render, se normaliza sola) | Cadena de conexión a la BD productiva |
| `Jwt__Key` | (cadena aleatoria ≥ 32 caracteres) | Secreto para firmar los JWT |
| `Cors__AllowedOrigins__0` | `https://TU-SPA.vercel.app` | Origen del SPA permitido por CORS |
| `ASPNETCORE_ENVIRONMENT` | `Production` | Entorno |

> Para generar una clave JWT fuerte: `openssl rand -base64 48`

---

## ☁️ Despliegue — todo en Render

Render sí ofrece **PostgreSQL gestionado**, así que **base de datos y API viven juntas en Render**, sin depender de Azure ni de ningún otro proveedor.

### Parte A — Base de datos: Render PostgreSQL

1. En [render.com](https://render.com) → **New → PostgreSQL**.
2. Ponle un nombre (p. ej. `gestor-proyectos-db`), región y plan **Free**.
3. **Create Database**. Espera a que quede en estado *Available*.
4. En la página de la base, copia el **Internal Database URL** (algo como `postgres://usuario:pass@host/db`) — úsalo como `ConnectionStrings__DefaultConnection` del Web Service **si ambos servicios están en la misma región de Render** (más rápido, no sale a internet). Si necesitas conectarte desde fuera de Render (tu máquina, para inspeccionar datos), usa el **External Database URL**.
5. La app detecta y convierte automáticamente esa URI al formato que necesita Npgsql — no hace falta reformatearla a mano (`Program.cs`, función `NormalizeConnectionString`).

> ⚠️ **El plan Free de Render PostgreSQL expira 30 días después de crearse** (Render borra la base). Para una entrega/demo que deba seguir funcionando después de esa ventana, recrea la base (y vuelve a correr las migraciones, son automáticas al arrancar) cerca de la fecha de entrega, o pasa a un plan pago antes de que expire.

### Parte B — API: Render Web Service (Docker)

1. Sube este repositorio a GitHub.
2. En [render.com](https://render.com) → **New → Web Service** → conecta el repo.
3. Render detecta el `Dockerfile`. Configura:
   - **Environment:** Docker
   - **Region:** la misma que la base de datos (para poder usar el Internal Database URL)
   - **Instance Type:** Free
4. En **Environment → Environment Variables** agrega:
   - `ConnectionStrings__DefaultConnection` = (el Internal Database URL de la Parte A)
   - `Jwt__Key` = (clave aleatoria ≥ 32 caracteres)
   - `Cors__AllowedOrigins__0` = `https://TU-SPA.vercel.app`
   - `ASPNETCORE_ENVIRONMENT` = `Production`
5. **Create Web Service**. Render construye la imagen y despliega.
6. Al arrancar, la app **aplica las migraciones automáticamente** contra la base de Render y siembra los datos si está vacía.
7. Verifica: `https://TU-API.onrender.com/health` → `Healthy` y `.../swagger`.

> El plan Free de Render "duerme" tras inactividad; la primera petición tras dormir tarda unos segundos. Es normal.

### Parte C — CORS

Cuando el SPA esté desplegado en Vercel, pon su URL exacta en `Cors__AllowedOrigins__0` en Render y **redeploy**. Así la API solo acepta peticiones desde tu SPA de producción.

### Migraciones en producción

Se ejecutan solas al iniciar (`DbInitializer.InitializeAsync` → `Database.Migrate()`).
Si prefieres aplicarlas manualmente desde tu máquina apuntando a la base de Render, usa el **External Database URL**:
```bash
dotnet ef database update --connection "Host=...;Port=5432;Database=...;Username=...;Password=...;Ssl Mode=Require"
```

---

## ✅ Reglas de negocio implementadas

- Acceso solo a proyectos donde el usuario es propietario o miembro.
- Roles por proyecto: **Owner** (todo), **Editor** (tareas/comentarios/adjuntos), **Viewer** (solo lectura).
- Un usuario solo elimina **sus propios** comentarios.
- Un proyecto **no** se puede eliminar si tiene tareas asociadas.
- Adjuntos: máximo **5 MB**, solo imágenes (jpeg, png, gif, webp) y PDF.
