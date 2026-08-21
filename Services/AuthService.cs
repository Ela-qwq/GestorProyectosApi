using GestorProyectosAPI.Common;
using GestorProyectosAPI.DTOs;
using GestorProyectosAPI.Models;
using GestorProyectosAPI.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GestorProyectosAPI.Services;

public interface IAuthService
{
    Task<AuthResponseDto> RegisterAsync(RegisterDto dto);
    Task<AuthResponseDto> LoginAsync(LoginDto dto);
    Task<AuthResponseDto> RefreshAsync(string refreshToken);
    Task LogoutAsync(string refreshToken);
}

public class AuthService : IAuthService
{
    private readonly IRepository<Usuario> _usuarios;
    private readonly IRepository<RefreshToken> _refreshTokens;
    private readonly ITokenService _tokens;
    private readonly IPasswordHasher<Usuario> _hasher;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IRepository<Usuario> usuarios,
        IRepository<RefreshToken> refreshTokens,
        ITokenService tokens,
        IPasswordHasher<Usuario> hasher,
        ILogger<AuthService> logger)
    {
        _usuarios = usuarios;
        _refreshTokens = refreshTokens;
        _tokens = tokens;
        _hasher = hasher;
        _logger = logger;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await _usuarios.AnyAsync(u => u.Email == email))
            throw ApiException.Conflict("Ya existe un usuario con ese email.");

        var usuario = new Usuario
        {
            Nombre = dto.Nombre.Trim(),
            Email = email,
            FechaRegistro = DateTime.UtcNow
        };
        usuario.PasswordHash = _hasher.HashPassword(usuario, dto.Password);

        await _usuarios.AddAsync(usuario);
        await _usuarios.SaveChangesAsync();
        _logger.LogInformation("Usuario registrado: {Email}", usuario.Email);

        return await IssueTokensAsync(usuario);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var usuario = await _usuarios.Query(tracking: false).FirstOrDefaultAsync(u => u.Email == email);
        if (usuario is null)
            throw ApiException.Unauthorized();

        var result = _hasher.VerifyHashedPassword(usuario, usuario.PasswordHash, dto.Password);
        if (result == PasswordVerificationResult.Failed)
            throw ApiException.Unauthorized();

        return await IssueTokensAsync(usuario);
    }

    public async Task<AuthResponseDto> RefreshAsync(string refreshToken)
    {
        var stored = await _refreshTokens.Query()
            .Include(r => r.Usuario)
            .FirstOrDefaultAsync(r => r.Token == refreshToken);

        if (stored is null || !stored.EstaActivo)
            throw ApiException.Unauthorized("Refresh token inválido o expirado.");

        // Rotación: se revoca el token usado y se emite uno nuevo.
        stored.Revocado = true;
        _refreshTokens.Update(stored);
        await _refreshTokens.SaveChangesAsync();

        return await IssueTokensAsync(stored.Usuario);
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var stored = await _refreshTokens.Query().FirstOrDefaultAsync(r => r.Token == refreshToken);
        if (stored is not null && !stored.Revocado)
        {
            stored.Revocado = true;
            _refreshTokens.Update(stored);
            await _refreshTokens.SaveChangesAsync();
        }
    }

    private async Task<AuthResponseDto> IssueTokensAsync(Usuario usuario)
    {
        var (accessToken, expiresIn) = _tokens.GenerateAccessToken(usuario);

        var refresh = new RefreshToken
        {
            Token = _tokens.GenerateRefreshToken(),
            UsuarioId = usuario.Id,
            ExpiraEn = DateTime.UtcNow.AddDays(_tokens.RefreshTokenDays),
            FechaCreacion = DateTime.UtcNow
        };
        await _refreshTokens.AddAsync(refresh);
        await _refreshTokens.SaveChangesAsync();

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = refresh.Token,
            ExpiresInSeconds = expiresIn,
            Usuario = new UsuarioDto
            {
                Id = usuario.Id,
                Nombre = usuario.Nombre,
                Email = usuario.Email,
                FechaRegistro = usuario.FechaRegistro
            }
        };
    }
}
