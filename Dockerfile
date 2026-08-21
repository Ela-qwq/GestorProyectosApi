# ---- Build ----
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["GestorProyectosAPI.csproj", "./"]
RUN dotnet restore "GestorProyectosAPI.csproj"
COPY . .
RUN dotnet publish "GestorProyectosAPI.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ---- Runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
# Render inyecta la variable PORT; la app la lee en Program.cs.
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
ENTRYPOINT ["dotnet", "GestorProyectosAPI.dll"]
