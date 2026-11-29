using Auth.Application.Common.Interfaces;
using Auth.Application.Common.Models;
using Auth.Application.DTOs;
using Auth.Domain.Entities;
using Auth.Domain.Enums;
using Auth.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Auth.Application.Services;

public class AuthService : IAuthService
{
    private const int RecoveryTokenValidityMinutes = 15;

    private readonly IAuthDbContext _dbContext;
    private readonly IJwtProvider _jwtProvider;
    private readonly IEmailSender _emailSender;
    private readonly FrontendSettings _frontendSettings;

    public AuthService(
        IAuthDbContext dbContext,
        IJwtProvider jwtProvider,
        IEmailSender emailSender,
        IOptions<FrontendSettings> frontendSettings)
    {
        _dbContext = dbContext;
        _jwtProvider = jwtProvider;
        _emailSender = emailSender;
        _frontendSettings = frontendSettings.Value;
    }

    public async Task<LoginResponseDto> LoginAsync(
        LoginRequestDto request,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken = default)
    {
        var identifier = (request.UsernameOrEmail ?? string.Empty).Trim();
        var normalizedUsername = User.NormalizeUsername(identifier);
        var normalizedEmail = identifier.ToLowerInvariant();

        var user = await _dbContext.Users
            .Include(u => u.Role)
            .Include(u => u.UsuarioRoles)
                .ThenInclude(link => link.Rol)
            .FirstOrDefaultAsync(
                u => u.Username == normalizedUsername || u.Email == normalizedEmail,
                cancellationToken);

        if (user is null)
        {
            _dbContext.SesionesAuditoria.Add(SesionAuditoria.Fallida(
                null, identifier, ipAddress ?? string.Empty, userAgent ?? string.Empty, "Credenciales no encontradas."));
            await _dbContext.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedAccessException("Usuario o contraseña incorrectos.");
        }

        if (user.Estado == UsuarioEstado.Bloqueado)
        {
            await RegisterFailedAuditAsync(user, identifier, ipAddress, userAgent, "Cuenta bloqueada por intentos fallidos.", cancellationToken);
            throw new ForbiddenException("La cuenta está bloqueada por intentos fallidos. Solicita el desbloqueo al administrador.");
        }

        if (user.Estado != UsuarioEstado.Activo || !user.IsActive)
        {
            await RegisterFailedAuditAsync(user, identifier, ipAddress, userAgent, "Cuenta inactiva.", cancellationToken);
            throw new ForbiddenException("La cuenta está inactiva. Contacta con el administrador.");
        }

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            user.RegistrarIntentoFallido();
            var motivo = user.Estado == UsuarioEstado.Bloqueado
                ? "Contraseña incorrecta. Cuenta bloqueada al alcanzar el límite de intentos."
                : "Contraseña incorrecta.";

            await RegisterFailedAuditAsync(user, identifier, ipAddress, userAgent, motivo, cancellationToken);
            throw new UnauthorizedAccessException("Usuario o contraseña incorrectos.");
        }

        user.RestablecerIntentos();

        var authorization = await UserAuthorizationHelper.GetAuthorizationAsync(
            _dbContext, user.Id, user.RoleId, cancellationToken);

        var jwt = _jwtProvider.GenerateToken(user, authorization.Permissions);

        _dbContext.SesionesAuditoria.Add(SesionAuditoria.Exitosa(
            user.Id,
            user.Username,
            ipAddress ?? string.Empty,
            userAgent ?? string.Empty,
            jwt.Jti,
            jwt.ExpiresAtUtc));

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new LoginResponseDto
        {
            AccessToken = jwt.Token,
            ExpiresAt = jwt.ExpiresAtUtc,
            User = new AuthenticatedUserDto
            {
                Id = user.PublicId,
                Username = user.Username,
                NombreCompleto = user.NombreCompleto,
                Email = user.Email,
                Roles = authorization.Roles,
                Permisos = authorization.Permissions
            }
        };
    }

    private async Task RegisterFailedAuditAsync(
        User user,
        string usernameIntentado,
        string? ipAddress,
        string? userAgent,
        string motivo,
        CancellationToken cancellationToken)
    {
        _dbContext.SesionesAuditoria.Add(SesionAuditoria.Fallida(
            user.Id, usernameIntentado, ipAddress ?? string.Empty, userAgent ?? string.Empty, motivo));
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ForgotPasswordAsync(
        ForgotPasswordRequestDto request,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var user = await _dbContext.Users
            .Include(u => u.TokensRecuperacion)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail && u.IsActive, cancellationToken);

        // Por seguridad no se revela si el correo existe o no.
        if (user is null)
        {
            return;
        }

        var token = TokenRecuperacion.GenerarToken();
        var expiresAtUtc = DateTime.UtcNow.AddMinutes(RecoveryTokenValidityMinutes);

        var recoveryToken = user.GenerarTokenRecuperacion(token, expiresAtUtc, ipAddress);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var resetUrl = $"{_frontendSettings.ResetPasswordUrl}?token={token}";

        var body = $"""
            <h2>Recuperaci&oacute;n de contrase&ntilde;a</h2>
            <p>Hola <b>{user.NombreCompleto}</b>, recibimos una solicitud para restablecer tu contrase&ntilde;a.</p>
            <p>Haz clic en el siguiente enlace para elegir una nueva contrase&ntilde;a:</p>
            <p><a href="{resetUrl}">Restablecer mi contrase&ntilde;a</a></p>
            <p>O copia este c&oacute;digo manualmente en la pantalla de restablecimiento:</p>
            <p style="font-size:20px;font-weight:bold;letter-spacing:2px;">{token}</p>
            <p>Este enlace vence en {RecoveryTokenValidityMinutes} minutos. Si no solicitaste este cambio, ignora este correo.</p>
            """;

        try
        {
            await _emailSender.SendAsync(
                user.Email,
                "Recuperación de contraseña - Jardinería Lurín",
                body,
                cancellationToken);
        }
        catch (Exception ex)
        {
            // El correo es la única entrega del token: si falla, el token no
            // debe quedar utilizable en la BD. Se guarda con token de cancelación
            // propio para que el rollback no dependa del request cancelado.
            _dbContext.TokensRecuperacion.Remove(recoveryToken);
            user.TokensRecuperacion.Remove(recoveryToken);
            await _dbContext.SaveChangesAsync(CancellationToken.None);
            throw new EmailDeliveryUnavailableException(ex);
        }

        // Sólo ahora se invalidan los enlaces anteriores: un SMTP caído no debe
        // dejar sin recuperación al usuario que ya tenía un correo válido.
        user.ConfirmarEnvioRecuperacion(recoveryToken);
        await _dbContext.SaveChangesAsync(CancellationToken.None);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
        {
            throw new DomainException("La nueva contraseña debe tener al menos 8 caracteres.");
        }

        var tokenHash = TokenRecuperacion.HashToken(request.Token);

        var recovery = await _dbContext.TokensRecuperacion
            .Include(t => t.Usuario)
                .ThenInclude(u => u.TokensRecuperacion)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (recovery is null || !recovery.EsValido)
        {
            throw new DomainException("El token de recuperación es inválido o ha expirado.");
        }

        var nuevoHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        recovery.Usuario.RestablecerContrasena(nuevoHash, request.Token);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
