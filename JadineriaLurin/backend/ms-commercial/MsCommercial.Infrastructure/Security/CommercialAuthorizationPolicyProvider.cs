using Microsoft.AspNetCore.Authorization;

namespace MsCommercial.Infrastructure.Security;

/// <summary>
/// Proveedor de las policies pos.read/pos.write del módulo. Se registra desde
/// AddInfrastructure para que Program.cs —fuera del alcance de esta corrección—
/// no tenga que cambiar: AddAuthorization() respeta un proveedor previo.
/// Los tokens de ms-auth exponen los permisos como claim "permission".
/// </summary>
public sealed class CommercialAuthorizationPolicyProvider : IAuthorizationPolicyProvider
{
    public Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (policyName is "pos.read" or "pos.write")
        {
            var permiso = policyName;
            var policy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .RequireAssertion(context =>
                    context.User.IsInRole("ADMIN")
                    || context.User.HasClaim("permission", permiso))
                .Build();

            return Task.FromResult<AuthorizationPolicy?>(policy);
        }

        return Task.FromResult<AuthorizationPolicy?>(null);
    }

    public Task<AuthorizationPolicy> GetDefaultPolicyAsync() =>
        Task.FromResult(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

    public Task<AuthorizationPolicy?> GetFallbackPolicyAsync() =>
        Task.FromResult<AuthorizationPolicy?>(null);
}
