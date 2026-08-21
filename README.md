# Gestor de Proyectos y Tareas — API (Backend)

API REST construida con **ASP.NET Core 8 + Entity Framework Core (Code First) + SQL Server**, con autenticación **JWT (access + refresh token)**, autorización por **ownership y rol dentro de cada proyecto**, documentación **Swagger** y manejo de errores con **ProblemDetails (RFC 7807)**.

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
- SQL Server (LocalDB en desarrollo · Azure SQL en producción)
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
- SQL Server LocalDB (viene con Visual Studio) o SQL Server Express
- Herramienta EF Core: `dotnet tool install --global dotnet-ef`

### Pasos
```bash
# 1. Restaurar y compilar
dotnet restore
dotnet build

# 2. (Opcional) Aplicar migraciones manualmente.
#    Nota: la app también aplica migraciones y siembra datos al arrancar.
dotnet ef database update

# 3. Ejecutar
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
| `ConnectionStrings__DefaultConnection` | `Server=tcp:...;Database=...;User ID=...;Password=...;Encrypt=True;` | Cadena de conexión a la BD productiva |
| `Jwt__Key` | (cadena aleatoria ≥ 32 caracteres) | Secreto para firmar los JWT |
| `Cors__AllowedOrigins__0` | `https://TU-SPA.vercel.app` | Origen del SPA permitido por CORS |
| `ASPNETCORE_ENVIRONMENT` | `Production` | Entorno |

> Para generar una clave JWT fuerte: `openssl rand -base64 48`

---

## ☁️ Despliegue

**Importante:** Render **no** ofrece SQL Server gestionado (solo PostgreSQL). Como el proyecto usa SQL Server, la **base de datos** se aloja en **Azure SQL (tier gratis)** y la **API** en **Render** (Docker). El código no cambia: solo la cadena de conexión.

### Parte A — Base de datos: Azure SQL Database (gratis)

1. Entra a [portal.azure.com](https://portal.azure.com) (crea cuenta gratuita / Azure for Students).
2. **Create a resource → SQL Database**.
3. Crea un **SQL Server** lógico: nombre, ubicación, y un **admin login + password** (guárdalos).
4. En **Compute + storage**, elige el tier **General Purpose · Serverless** y activa la opción **Free offer** (si está disponible) para no pagar.
5. En **Networking**: activa **"Allow Azure services..."** y agrega tu IP; para pruebas puedes permitir el rango `0.0.0.0` (menos seguro, solo temporal).
6. Al terminar, copia la **cadena de conexión ADO.NET** (Database → *Connection strings*) y reemplaza `{your_password}` por tu contraseña. Esa es tu `ConnectionStrings__DefaultConnection`.

*(Alternativas 100% gratuitas de SQL Server: [Somee.com](https://somee.com) o [MonsterASP.NET](https://monsterasp.net) — pero Azure SQL es la más estable.)*

### Parte B — API: Render (Docker)

1. Sube este repositorio a GitHub.
2. Entra a [render.com](https://render.com) → **New → Web Service** → conecta el repo.
3. Render detecta el `Dockerfile`. Configura:
   - **Environment:** Docker
   - **Region / Branch:** los que prefieras
   - **Instance Type:** Free
4. En **Environment → Environment Variables** agrega:
   - `ConnectionStrings__DefaultConnection` = (la de Azure SQL)
   - `Jwt__Key` = (clave aleatoria ≥ 32 caracteres)
   - `Cors__AllowedOrigins__0` = `https://TU-SPA.vercel.app`
   - `ASPNETCORE_ENVIRONMENT` = `Production`
5. **Create Web Service**. Render construye la imagen y despliega.
6. Al arrancar, la app **aplica las migraciones automáticamente** contra Azure SQL y siembra los datos si la BD está vacía.
7. Verifica: `https://TU-API.onrender.com/health` → `Healthy` y `.../swagger`.

> El plan Free de Render "duerme" tras inactividad; la primera petición tras dormir tarda unos segundos. Es normal.

### Parte C — CORS

Cuando el SPA esté desplegado en Vercel, pon su URL exacta en `Cors__AllowedOrigins__0` en Render y **redeploy**. Así la API solo acepta peticiones desde tu SPA de producción.

### Migraciones en producción

Se ejecutan solas al iniciar (`DbInitializer.InitializeAsync` → `Database.Migrate()`).
Si prefieres aplicarlas manualmente desde tu máquina apuntando a Azure SQL:
```bash
dotnet ef database update --connection "Server=tcp:...;Database=...;User ID=...;Password=...;Encrypt=True;"
```

---

## ✅ Reglas de negocio implementadas

- Acceso solo a proyectos donde el usuario es propietario o miembro.
- Roles por proyecto: **Owner** (todo), **Editor** (tareas/comentarios/adjuntos), **Viewer** (solo lectura).
- Un usuario solo elimina **sus propios** comentarios.
- Un proyecto **no** se puede eliminar si tiene tareas asociadas.
- Adjuntos: máximo **5 MB**, solo imágenes (jpeg, png, gif, webp) y PDF.
