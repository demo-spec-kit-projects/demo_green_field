using Domain.Authorization;
using Domain.Roles;
using Infrastructure.Identity;

namespace Application.Authorization;

public sealed record AuthorizationRequest(string Resource, string Action, Guid? TenantId);

public sealed class AuthorizationEvaluator(IdentityContext identity)
{
    public bool IsAllowed(AuthorizationRequest request, IEnumerable<(RoleType RoleType, Guid? TenantId, IReadOnlyCollection<Permission> Permissions)> grants)
    {
        if (!identity.CanManage(DateTimeOffset.UtcNow) || string.IsNullOrWhiteSpace(request.Resource) || string.IsNullOrWhiteSpace(request.Action))
        {
            return false;
        }

        if (request.TenantId is null && !identity.Roles.Contains(AdministrativeRole.PlatformAdmin) && !identity.Roles.Contains(AdministrativeRole.SystemAdmin))
        {
            return false;
        }

        return grants.Any(grant => IsGrantInScope(grant, request)
            && grant.Permissions.Any(permission => permission.Resource == request.Resource && permission.Action == request.Action));
    }

    private bool IsGrantInScope((RoleType RoleType, Guid? TenantId, IReadOnlyCollection<Permission> Permissions) grant, AuthorizationRequest request)
    {
        if (grant.RoleType == RoleType.Tenant && grant.TenantId != request.TenantId)
        {
            return false;
        }

        if (grant.RoleType == RoleType.Platform && !identity.Roles.Contains(AdministrativeRole.PlatformAdmin))
        {
            return false;
        }

        return grant.Permissions.All(permission => permission.ScopeType != "tenant" || request.TenantId is not null && permission.ScopeValue == request.TenantId.Value.ToString());
    }
}
