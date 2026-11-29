using Auth.Application.Common.Interfaces;
using Auth.Application.Common.Models;
using Auth.Application.DTOs;
using Auth.Domain.Entities;
using Auth.Domain.Enums;
using Auth.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Auth.Application.Services;

public class AuthManagementService : IAuthManagementService
{
    private const int RecoveryTokenValidityMinutes = 15;
    private const int MaxListRows = 500;

    private readonly IAuthDbContext _dbContext;
    private readonly IEmailSender _emailSender;
    private readonly FrontendSettings _frontendSettings;
    private readonly IRevocationCache _revocationCache;

    public AuthManagementService(
        IAuthDbContext dbContext,
        IEmailSender emailSender,
        IOptions<FrontendSettings> frontendSettings,
        IRevocationCache revocationCache)
    {
        _dbContext = dbContext;
        _emailSender = emailSender;
        _frontendSettings = frontendSettings.Value;
        _revocationCache = revocationCache;
    }

    public async Task<UserProfileDto> GetProfileAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(publicId, cancellationToken);
        var authorization = await UserAuthorizationHelper.GetAuthorizationAsync(
            _dbContext, user.Id, user.RoleId, cancellationToken);

        return new UserProfileDto
        {
            Id = user.PublicId,
            Username = user.Username,
            NombreCompleto = user.NombreCompleto,
            Email = user.Email,
            Telefono = user.Telefono,
            Estado = user.Estado.ToString(),
            Roles = authorization.Roles,
            Permisos = authorization.Permissions
        };
    }

    public async Task UpdateOwnProfileAsync(
        Guid publicId,
        UpdateOwnProfileDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(publicId, cancellationToken);
        var email = request.Email.Trim().ToLowerInvariant();

        var duplicateEmail = await _dbContext.Users.AnyAsync(
            item => item.Id != user.Id && item.Email == email,
            cancellationToken);

        if (duplicateEmail)
        {
            throw new ConflictException("El correo ya está registrado por otro usuario.");
        }

        // Sólo datos personales: username, rol, estado y permisos quedan fuera.
        user.UpdateProfile(request.NombreCompleto, request.Telefono, email);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RevokeSessionAsync(string jti, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(jti))
        {
            return;
        }

        var session = await _dbContext.SesionesAuditoria
            .FirstOrDefaultAsync(item => item.TokenJwtId == jti, cancellationToken);

        if (session is null)
        {
            return;
        }

        session.Revocar();
        _revocationCache.MarkRevoked(jti, SessionExpiration(session.FechaExpiracion));
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task ChangePasswordAsync(Guid publicId, ChangePasswordDto request, CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(publicId, cancellationToken);

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("La contraseña actual no es correcta.");
        }

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
        {
            throw new DomainException("La nueva contraseña debe tener al menos 8 caracteres.");
        }

        user.ChangePassword(BCrypt.Net.BCrypt.HashPassword(request.NewPassword));
        user.RestablecerIntentos();
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<UsuarioSummaryDto>> GetUsersAsync(
        string? search,
        string? rol,
        string? estado,
        CancellationToken cancellationToken = default)
    {
        var term = search?.Trim().ToLowerInvariant();
        var rolFiltro = rol?.Trim();

        UsuarioEstado? estadoFiltro = null;
        if (!string.IsNullOrWhiteSpace(estado))
        {
            if (!Enum.TryParse(estado.Trim(), ignoreCase: true, out UsuarioEstado parsed))
            {
                return new List<UsuarioSummaryDto>();
            }
            estadoFiltro = parsed;
        }

        var users = await _dbContext.Users
            .Include(u => u.Role)
            .Include(u => u.UsuarioRoles)
                .ThenInclude(link => link.Rol)
            .AsNoTracking()
            .Where(u => string.IsNullOrEmpty(term)
                        || u.Username.ToLower().Contains(term)
                        || u.NombreCompleto.ToLower().Contains(term)
                        || u.Email.ToLower().Contains(term))
            .Where(u => string.IsNullOrEmpty(rolFiltro)
                        || (u.Role != null && u.Role.Name == rolFiltro)
                        || u.UsuarioRoles.Any(link => link.Rol != null && link.Rol.Name == rolFiltro))
            .Where(u => !estadoFiltro.HasValue || u.Estado == estadoFiltro.Value)
            .OrderBy(u => u.NombreCompleto)
            .Take(MaxListRows)
            .ToListAsync(cancellationToken);

        var result = new List<UsuarioSummaryDto>();

        foreach (var user in users)
        {
            var roles = user.UsuarioRoles
                .Where(link => link.Rol is not null)
                .Select(link => link.Rol.Name)
                .ToList();

            if (roles.Count == 0 && user.Role is not null)
            {
                roles.Add(user.Role.Name);
            }

            result.Add(new UsuarioSummaryDto
            {
                Id = user.PublicId,
                Username = user.Username,
                NombreCompleto = user.NombreCompleto,
                Email = user.Email,
                Telefono = user.Telefono,
                Estado = user.Estado.ToString(),
                Roles = roles,
                IntentosFallidos = user.IntentosFallidos,
                CreatedAt = user.CreatedAtUtc
            });
        }

        return result;
    }

    public async Task<List<UserLookupDto>> GetUsersByRoleAsync(string roleCode, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(roleCode))
        {
            throw new DomainException("El código de rol es obligatorio.");
        }

        // DRIVER y DELIVERY son alias funcionales para los selectores de reparto.
        var acceptedCodes = roleCode.Equals(Role.Names.Driver, StringComparison.OrdinalIgnoreCase)
            ? new[] { Role.Names.Driver, Role.Names.Delivery }
            : roleCode.Equals(Role.Names.Delivery, StringComparison.OrdinalIgnoreCase)
                ? new[] { Role.Names.Delivery, Role.Names.Driver }
                : new[] { roleCode };

        var users = await _dbContext.Users
            .Include(u => u.Role)
            .Include(u => u.UsuarioRoles)
                .ThenInclude(link => link.Rol)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        return users
            .Where(user => user.Estado == UsuarioEstado.Activo)
            .Where(user =>
                (user.Role is not null && acceptedCodes.Contains(user.Role.Name, StringComparer.OrdinalIgnoreCase))
                || user.UsuarioRoles.Any(link =>
                    link.Rol is not null && acceptedCodes.Contains(link.Rol.Name, StringComparer.OrdinalIgnoreCase)))
            .Select(user => new UserLookupDto
            {
                Id = user.PublicId,
                NombreCompleto = user.NombreCompleto,
                Email = user.Email,
                Telefono = user.Telefono
            })
            .OrderBy(user => user.NombreCompleto)
            .ToList();
    }

    public async Task<Guid> CreateUserAsync(CreateUsuarioDto request, CancellationToken cancellationToken = default)
    {
        var normalizedUsername = User.NormalizeUsername(request.Username);
        var normalizedEmail = request.Email.Trim().ToLowerInvariant();

        var exists = await _dbContext.Users.AnyAsync(
            user => user.Username == normalizedUsername || user.Email == normalizedEmail,
            cancellationToken);

        if (exists)
        {
            throw new ConflictException("El username o el correo ya están registrados.");
        }

        var roles = await ResolveRolesAsync(request.RolesIds, cancellationToken);
        if (roles.Count == 0)
        {
            throw new DomainException("Debe asignar al menos un rol al usuario.");
        }

        var primaryRole = roles[0];
        var user = User.Create(
            request.Username,
            BCrypt.Net.BCrypt.HashPassword(request.Password),
            request.Email,
            primaryRole.Name,
            request.NombreCompleto,
            request.Telefono);

        user.AssignRole(primaryRole);

        // El usuario necesita Id persistido antes de crear usuario_roles: si se
        // insertan ambos en el mismo lote, la FK queda apuntando a Id = 0.
        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await SyncRolesAsync(user, roles, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return user.PublicId;
    }

    public async Task UpdateUserAsync(
        Guid publicId,
        Guid currentUserPublicId,
        UpdateUsuarioDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(publicId, cancellationToken, includeRoles: true);
        var roles = await ResolveRolesAsync(request.RolesIds, cancellationToken);

        if (roles.Count == 0)
        {
            throw new DomainException("Debe asignar al menos un rol al usuario.");
        }

        await EnsureAdminGovernanceAsync(
            user,
            roles.Any(role => role.Name == Role.Names.Admin),
            currentUserPublicId,
            "quitar el rol de administrador a",
            cancellationToken);

        var duplicateEmail = await _dbContext.Users.AnyAsync(
            item => item.Id != user.Id && item.Email == request.Email.Trim().ToLowerInvariant(),
            cancellationToken);

        if (duplicateEmail)
        {
            throw new ConflictException("El correo ya está registrado por otro usuario.");
        }

        user.UpdateProfile(request.NombreCompleto, request.Telefono, request.Email);
        user.SetLegacyRole(roles[0]);
        await SyncRolesAsync(user, roles, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateUserStatusAsync(
        Guid publicId,
        Guid currentUserPublicId,
        UpdateUserStatusDto request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<UsuarioEstado>(request.Estado, ignoreCase: true, out var estado))
        {
            throw new DomainException($"El estado '{request.Estado}' no es válido. Use Activo, Inactivo o Bloqueado.");
        }

        var user = await GetUserAsync(publicId, cancellationToken, includeRoles: true);

        await EnsureAdminGovernanceAsync(
            user,
            estado == UsuarioEstado.Activo,
            currentUserPublicId,
            "desactivar o bloquear",
            cancellationToken);

        user.SetEstado(estado);

        // Resiliencia/seguridad: al desactivar o bloquear, revocar sesiones activas
        // para que el token no siga siendo utilizable en servicios que consulten revocación.
        if (estado != UsuarioEstado.Activo)
        {
            await RevokeActiveSessionsAsync(user.Id, cancellationToken);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteUserAsync(
        Guid publicId,
        Guid currentUserPublicId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(publicId, cancellationToken, includeRoles: true);

        if (user.PublicId == currentUserPublicId)
        {
            throw new ForbiddenException("No puedes eliminar tu propia cuenta.");
        }

        await EnsureAdminGovernanceAsync(
            user,
            targetRemainsAdmin: false,
            currentUserPublicId,
            "eliminar",
            cancellationToken);

        // Cerrar las sesiones activas antes de borrar el usuario permite que
        // ms-auth las rechace al instante desde la caché de revocaciones.
        await RevokeActiveSessionsAsync(user.Id, cancellationToken);

        _dbContext.Users.Remove(user);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SendPasswordRecoveryAsync(
        Guid publicId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(
            publicId,
            cancellationToken,
            includeRoles: true,
            includeRecoveryTokens: true);

        if (user.Estado != UsuarioEstado.Activo || !user.IsActive)
        {
            throw new DomainException("El usuario debe estar activo para recuperar su contraseña.");
        }

        var token = TokenRecuperacion.GenerarToken();
        var expiresAtUtc = DateTime.UtcNow.AddMinutes(RecoveryTokenValidityMinutes);

        var recoveryToken = user.GenerarTokenRecuperacion(token, expiresAtUtc, ipAddress);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var resetUrl = $"{_frontendSettings.ResetPasswordUrl}?token={token}";
        var body = $"""
            <h2>Recuperaci&oacute;n de contrase&ntilde;a</h2>
            <p>Hola <b>{user.NombreCompleto}</b>, un administrador inici&oacute; la recuperaci&oacute;n de tu contrase&ntilde;a.</p>
            <p>Haz clic en el siguiente enlace para elegir una nueva contrase&ntilde;a:</p>
            <p><a href="{resetUrl}">Restablecer mi contrase&ntilde;a</a></p>
            <p>O copia este c&oacute;digo manualmente en la pantalla de restablecimiento:</p>
            <p style="font-size:20px;font-weight:bold;letter-spacing:2px;">{token}</p>
            <p>Este enlace vence en {RecoveryTokenValidityMinutes} minutos. Si no esperabas este correo, contacta con el administrador.</p>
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
            // Si el SMTP falla, se revierte la persistencia del token para que
            // nadie pueda restablecer la contraseña con un código nunca entregado.
            // Los enlaces emitidos antes siguen vigentes: no se invalidaron.
            _dbContext.TokensRecuperacion.Remove(recoveryToken);
            user.TokensRecuperacion.Remove(recoveryToken);
            await _dbContext.SaveChangesAsync(CancellationToken.None);
            throw new EmailDeliveryUnavailableException(ex);
        }

        user.ConfirmarEnvioRecuperacion(recoveryToken);
        await _dbContext.SaveChangesAsync(CancellationToken.None);
    }

    public async Task<List<RolDetailDto>> GetRolesAsync(CancellationToken cancellationToken = default)
    {
        var roles = await _dbContext.Roles
            .Include(role => role.RolPermisos)
                .ThenInclude(link => link.Permiso)
            .AsNoTracking()
            .OrderBy(role => role.Codigo)
            .ToListAsync(cancellationToken);

        return roles.Select(role => new RolDetailDto
        {
            Id = role.PublicId,
            Codigo = role.Codigo,
            Nombre = role.Nombre,
            Descripcion = role.Descripcion,
            Permisos = role.RolPermisos
                .Where(link => link.Permiso is not null)
                .Select(link => new PermisoDto
                {
                    Id = link.Permiso.PublicId,
                    CodigoPermiso = link.Permiso.CodigoPermiso,
                    Modulo = link.Permiso.Modulo,
                    Descripcion = link.Permiso.Descripcion
                })
                .OrderBy(permission => permission.CodigoPermiso)
                .ToList()
        }).ToList();
    }

    public async Task UpdateRolePermissionsAsync(Guid publicId, UpdateRolePermissionsDto request, CancellationToken cancellationToken = default)
    {
        var role = await GetRoleAsync(publicId, cancellationToken, includePermissions: true);
        var permissionIds = request.PermisosIds.Distinct().ToList();

        var permissions = await _dbContext.Permisos
            .Where(permission => permissionIds.Contains(permission.PublicId))
            .ToListAsync(cancellationToken);

        foreach (var link in role.RolPermisos.ToList())
        {
            _dbContext.RolPermisos.Remove(link);
        }

        foreach (var permission in permissions)
        {
            _dbContext.RolPermisos.Add(new RolPermiso(role.Id, permission.Id));
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<PermisoDto>> GetPermissionsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Permisos
            .AsNoTracking()
            .Select(permission => new PermisoDto
            {
                Id = permission.PublicId,
                CodigoPermiso = permission.CodigoPermiso,
                Modulo = permission.Modulo,
                Descripcion = permission.Descripcion
            })
            .OrderBy(permission => permission.CodigoPermiso)
            .ToListAsync(cancellationToken);
    }

    public async Task<UsuarioPermisosDto> GetUserPermissionsAsync(
        Guid publicId,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(publicId, cancellationToken, includeRoles: true);
        var authorization = await UserAuthorizationHelper.GetAuthorizationAsync(
            _dbContext, user.Id, user.RoleId, cancellationToken);
        var overrides = await UserAuthorizationHelper.GetOverridesAsync(_dbContext, user.Id, cancellationToken);

        var roleIds = user.UsuarioRoles.Select(link => link.RolId).Distinct().ToList();
        if (roleIds.Count == 0 && user.RoleId > 0)
        {
            roleIds.Add(user.RoleId);
        }

        var rolePermissions = await _dbContext.RolPermisos
            .AsNoTracking()
            .Include(link => link.Permiso)
            .Where(link => roleIds.Contains(link.RolId))
            .Select(link => new PermisoDto
            {
                Id = link.Permiso.PublicId,
                CodigoPermiso = link.Permiso.CodigoPermiso,
                Modulo = link.Permiso.Modulo,
                Descripcion = link.Permiso.Descripcion
            })
            .ToListAsync(cancellationToken);

        return new UsuarioPermisosDto
        {
            UsuarioId = user.PublicId,
            Roles = authorization.Roles,
            PermisosRol = rolePermissions
                .GroupBy(permission => permission.Id)
                .Select(group => group.First())
                .OrderBy(permission => permission.CodigoPermiso)
                .ToList(),
            Ajustes = overrides.Select(item => new UsuarioPermisoDetalleDto
            {
                PermisoId = item.PermisoId,
                CodigoPermiso = item.CodigoPermiso,
                Modulo = item.Modulo,
                Tipo = item.Tipo.ToString()
            }).ToList(),
            PermisosEfectivos = authorization.Permissions
        };
    }

    public async Task UpdateUserPermissionsAsync(
        Guid publicId,
        UpdateUsuarioPermisosDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(publicId, cancellationToken);

        // Un permiso repetido se resuelve con el último valor enviado.
        var items = (request.Items ?? new List<UsuarioPermisoItemDto>())
            .GroupBy(item => item.PermisoId)
            .Select(group => group.Last())
            .ToList();

        var permissionIds = items.Select(item => item.PermisoId).Distinct().ToList();
        var permissions = permissionIds.Count == 0
            ? new Dictionary<Guid, Permiso>()
            : await _dbContext.Permisos
                .Where(permission => permissionIds.Contains(permission.PublicId))
                .ToDictionaryAsync(permission => permission.PublicId, cancellationToken);

        if (permissions.Count != permissionIds.Count)
        {
            throw new NotFoundException("Uno o más permisos seleccionados no existen.");
        }

        var parsedItems = new List<(Permiso Permiso, PermisoOverride Tipo)>();
        foreach (var item in items)
        {
            if (!Enum.TryParse<PermisoOverride>(item.Tipo, ignoreCase: true, out var tipo))
            {
                throw new DomainException($"El tipo de ajuste '{item.Tipo}' no es válido. Use Grant o Deny.");
            }

            parsedItems.Add((permissions[item.PermisoId], tipo));
        }

        var existing = await _dbContext.UsuarioPermisos
            .Where(link => link.UsuarioId == user.Id)
            .ToListAsync(cancellationToken);

        foreach (var link in existing)
        {
            _dbContext.UsuarioPermisos.Remove(link);
        }

        foreach (var (permission, tipo) in parsedItems)
        {
            _dbContext.UsuarioPermisos.Add(new UsuarioPermiso(user.Id, permission.Id, tipo));
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        // Los permisos viajan dentro del JWT: revocar sesiones fuerza un token nuevo.
        await RevokeActiveSessionsAsync(user.Id, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<SesionAuditoriaDto>> GetAuditLogsAsync(
        Guid? usuarioId,
        bool? exitoso,
        DateTime? fechaInicio,
        DateTime? fechaFin,
        CancellationToken cancellationToken = default)
    {
        int? internalUserId = null;
        if (usuarioId.HasValue)
        {
            var user = await _dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.PublicId == usuarioId.Value, cancellationToken);
            if (user is null)
            {
                return new List<SesionAuditoriaDto>();
            }

            internalUserId = user.Id;
        }

        return await _dbContext.SesionesAuditoria
            .AsNoTracking()
            .Where(session => !internalUserId.HasValue || session.UsuarioId == internalUserId.Value)
            .Where(session => !exitoso.HasValue || session.Exitoso == exitoso.Value)
            .Where(session => !fechaInicio.HasValue || session.FechaInicio >= fechaInicio.Value)
            .Where(session => !fechaFin.HasValue || session.FechaInicio <= fechaFin.Value)
            .OrderByDescending(session => session.FechaInicio)
            .Take(MaxListRows)
            .Select(session => new SesionAuditoriaDto
            {
                Id = session.PublicId,
                UsuarioId = session.Usuario != null ? session.Usuario.PublicId : null,
                UsernameIntentado = session.UsernameIntentado,
                FechaInicio = session.FechaInicio,
                FechaExpiracion = session.FechaExpiracion,
                DireccionIp = session.DireccionIp,
                UserAgent = session.UserAgent,
                TokenJwtId = session.TokenJwtId,
                Exitoso = session.Exitoso,
                MotivoFallo = session.MotivoFallo,
                Revocado = session.Revocado
            })
            .ToListAsync(cancellationToken);
    }

    public async Task RevokeAuditLogAsync(Guid publicId, CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.SesionesAuditoria
            .FirstOrDefaultAsync(item => item.PublicId == publicId, cancellationToken);

        if (session is null)
        {
            throw new NotFoundException("La sesión de auditoría no existe.");
        }

        session.Revocar();
        if (!string.IsNullOrWhiteSpace(session.TokenJwtId))
        {
            _revocationCache.MarkRevoked(session.TokenJwtId, SessionExpiration(session.FechaExpiracion));
        }
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<User> GetUserAsync(
        Guid publicId,
        CancellationToken cancellationToken,
        bool includeRoles = false,
        bool includeRecoveryTokens = false)
    {
        var query = _dbContext.Users
            .Include(user => user.Role)
            .AsQueryable();

        if (includeRoles)
        {
            query = query
                .Include(user => user.UsuarioRoles)
                    .ThenInclude(link => link.Rol);
        }

        if (includeRecoveryTokens)
        {
            query = query.Include(user => user.TokensRecuperacion);
        }

        var user = await query.FirstOrDefaultAsync(item => item.PublicId == publicId, cancellationToken);

        return user ?? throw new NotFoundException("El usuario no existe.");
    }

    private async Task<Role> GetRoleAsync(Guid publicId, CancellationToken cancellationToken, bool includePermissions = false)
    {
        var query = _dbContext.Roles.AsQueryable();

        if (includePermissions)
        {
            query = query.Include(role => role.RolPermisos);
        }

        var role = await query.FirstOrDefaultAsync(item => item.PublicId == publicId, cancellationToken);

        return role ?? throw new NotFoundException("El rol no existe.");
    }

    private async Task<List<Role>> ResolveRolesAsync(IEnumerable<Guid> roleIds, CancellationToken cancellationToken)
    {
        var ids = roleIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return new List<Role>();
        }

        var roles = await _dbContext.Roles
            .Where(role => ids.Contains(role.PublicId))
            .ToListAsync(cancellationToken);

        if (roles.Count != ids.Count)
        {
            throw new NotFoundException("Uno o más roles seleccionados no existen.");
        }

        return roles;
    }

    private async Task SyncRolesAsync(User user, IReadOnlyCollection<Role> roles, CancellationToken cancellationToken)
    {
        var existingLinks = await _dbContext.UsuarioRoles
            .Where(link => link.UsuarioId == user.Id)
            .ToListAsync(cancellationToken);

        foreach (var link in existingLinks)
        {
            _dbContext.UsuarioRoles.Remove(link);
        }

        foreach (var role in roles)
        {
            _dbContext.UsuarioRoles.Add(new UsuarioRol(user.Id, role.Id));
        }
    }

    private static bool IsAdmin(User user) =>
        user.Role?.Name == Role.Names.Admin
        || user.UsuarioRoles.Any(link => link.Rol?.Name == Role.Names.Admin);

    private async Task EnsureAdminGovernanceAsync(
        User user,
        bool targetRemainsAdmin,
        Guid currentUserPublicId,
        string action,
        CancellationToken cancellationToken)
    {
        if (!IsAdmin(user) || targetRemainsAdmin)
        {
            return;
        }

        if (user.PublicId == currentUserPublicId)
        {
            throw new ForbiddenException($"No puedes {action} tu propia cuenta de administrador.");
        }

        var otherActiveAdmins = await _dbContext.Users.CountAsync(
            item => item.Id != user.Id
                    && item.Estado == UsuarioEstado.Activo
                    && ((item.Role != null && item.Role.Name == Role.Names.Admin)
                        || item.UsuarioRoles.Any(link =>
                            link.Rol != null && link.Rol.Name == Role.Names.Admin)),
            cancellationToken);

        if (otherActiveAdmins == 0)
        {
            throw new DomainException($"No se puede {action} el último administrador activo.");
        }
    }

    private async Task RevokeActiveSessionsAsync(int userId, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var activeSessions = await _dbContext.SesionesAuditoria
            .Where(session => session.UsuarioId == userId
                              && session.Exitoso
                              && !session.Revocado
                              && (session.FechaExpiracion == null || session.FechaExpiracion > now))
            .ToListAsync(cancellationToken);

        foreach (var session in activeSessions)
        {
            session.Revocar();
            if (!string.IsNullOrWhiteSpace(session.TokenJwtId))
            {
                _revocationCache.MarkRevoked(session.TokenJwtId, SessionExpiration(session.FechaExpiracion));
            }
        }
    }

    private static DateTimeOffset SessionExpiration(DateTime? fechaExpiracion) =>
        fechaExpiracion is { } fecha
            ? new DateTimeOffset(DateTime.SpecifyKind(fecha, DateTimeKind.Utc))
            : DateTimeOffset.UtcNow.AddDays(1);
}
