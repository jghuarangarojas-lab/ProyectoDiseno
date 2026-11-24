using Auth.Application.DTOs;

namespace Auth.Application.Services;

public interface IAuthManagementService
{
    Task<UserProfileDto> GetProfileAsync(Guid publicId, CancellationToken cancellationToken = default);
    Task RevokeSessionAsync(string jti, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(Guid publicId, ChangePasswordDto request, CancellationToken cancellationToken = default);

    Task<List<UsuarioSummaryDto>> GetUsersAsync(
        string? search,
        string? rol,
        string? estado,
        CancellationToken cancellationToken = default);

    Task<List<UserLookupDto>> GetUsersByRoleAsync(string roleCode, CancellationToken cancellationToken = default);
    Task<Guid> CreateUserAsync(CreateUsuarioDto request, CancellationToken cancellationToken = default);
    Task UpdateUserAsync(Guid publicId, UpdateUsuarioDto request, CancellationToken cancellationToken = default);
    Task UpdateUserStatusAsync(Guid publicId, UpdateUserStatusDto request, CancellationToken cancellationToken = default);

    Task<List<RolDetailDto>> GetRolesAsync(CancellationToken cancellationToken = default);
    Task UpdateRolePermissionsAsync(Guid publicId, UpdateRolePermissionsDto request, CancellationToken cancellationToken = default);

    Task<List<SesionAuditoriaDto>> GetAuditLogsAsync(
        Guid? usuarioId,
        bool? exitoso,
        DateTime? fechaInicio,
        DateTime? fechaFin,
        CancellationToken cancellationToken = default);

    Task RevokeAuditLogAsync(Guid publicId, CancellationToken cancellationToken = default);
}
