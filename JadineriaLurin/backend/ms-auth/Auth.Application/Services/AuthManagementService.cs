using Auth.Application.Common.Interfaces;
using Auth.Application.DTOs;
using Auth.Domain.Entities;
using Auth.Domain.Enums;
using Auth.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace Auth.Application.Services;

public class AuthManagementService : IAuthManagementService
{
    private readonly IAuthDbContext _dbContext;

    public AuthManagementService(IAuthDbContext dbContext)
    {
        _dbContext = dbContext;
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

        var users = await _dbContext.Users
            .Include(u => u.Role)
            .Include(u => u.UsuarioRoles)
                .ThenInclude(link => link.Rol)
            .AsNoTracking()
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

            if (!string.IsNullOrWhiteSpace(term)
                && !user.Username.Contains(term, StringComparison.OrdinalIgnoreCase)
                && !user.NombreCompleto.Contains(term, StringComparison.OrdinalIgnoreCase)
                && !user.Email.Contains(term, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(rol)
                && !roles.Any(code => code.Equals(rol, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(estado)
                && !user.Estado.ToString().Equals(estado, StringComparison.OrdinalIgnoreCase))
            {
                continue;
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

        return result.OrderBy(user => user.NombreCompleto).ToList();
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
        await SyncRolesAsync(user, roles, cancellationToken);

        _dbContext.Users.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return user.PublicId;
    }

    public async Task UpdateUserAsync(Guid publicId, UpdateUsuarioDto request, CancellationToken cancellationToken = default)
    {
        var user = await GetUserAsync(publicId, cancellationToken, includeRoles: true);
        var roles = await ResolveRolesAsync(request.RolesIds, cancellationToken);

        if (roles.Count == 0)
        {
            throw new DomainException("Debe asignar al menos un rol al usuario.");
        }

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

    public async Task UpdateUserStatusAsync(Guid publicId, UpdateUserStatusDto request, CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<UsuarioEstado>(request.Estado, ignoreCase: true, out var estado))
        {
            throw new DomainException($"El estado '{request.Estado}' no es válido. Use Activo, Inactivo o Bloqueado.");
        }

        var user = await GetUserAsync(publicId, cancellationToken);
        user.SetEstado(estado);

        // Resiliencia/seguridad: al desactivar o bloquear, revocar sesiones activas
        // para que el token no siga siendo utilizable en servicios que consulten revocación.
        if (estado != UsuarioEstado.Activo)
        {
            var now = DateTime.UtcNow;
            var activeSessions = await _dbContext.SesionesAuditoria
                .Where(s => s.UsuarioId == user.Id
                            && s.Exitoso
                            && !s.Revocado
                            && (s.FechaExpiracion == null || s.FechaExpiracion > now))
                .ToListAsync(cancellationToken);

            foreach (var session in activeSessions)
            {
                session.Revocar();
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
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

        var sessions = await _dbContext.SesionesAuditoria
            .Include(session => session.Usuario)
            .AsNoTracking()
            .Where(session => !internalUserId.HasValue || session.UsuarioId == internalUserId.Value)
            .Where(session => !exitoso.HasValue || session.Exitoso == exitoso.Value)
            .Where(session => !fechaInicio.HasValue || session.FechaInicio >= fechaInicio.Value)
            .Where(session => !fechaFin.HasValue || session.FechaInicio <= fechaFin.Value)
            .OrderByDescending(session => session.FechaInicio)
            .ToListAsync(cancellationToken);

        return sessions.Select(session => new SesionAuditoriaDto
        {
            Id = session.PublicId,
            UsuarioId = session.Usuario?.PublicId,
            UsernameIntentado = session.UsernameIntentado,
            FechaInicio = session.FechaInicio,
            FechaExpiracion = session.FechaExpiracion,
            DireccionIp = session.DireccionIp,
            UserAgent = session.UserAgent,
            TokenJwtId = session.TokenJwtId,
            Exitoso = session.Exitoso,
            MotivoFallo = session.MotivoFallo,
            Revocado = session.Revocado
        }).ToList();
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
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<User> GetUserAsync(Guid publicId, CancellationToken cancellationToken, bool includeRoles = false)
    {
        var query = _dbContext.Users
            .Include(user => user.Role)
            .AsQueryable();

        if (includeRoles)
        {
            query = query.Include(user => user.UsuarioRoles);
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
}
