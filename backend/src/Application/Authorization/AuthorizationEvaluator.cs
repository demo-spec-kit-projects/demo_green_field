using Domain.Authorization;
using Domain.Roles;
using Infrastructure.Identity;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Application.Authorization;

public sealed record AuthorizationRequest(string Resource, string Action, Guid? TenantId);

public sealed class AuthorizationEvaluator(IdentityContext identity, AppDbContext? db = null)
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

    public async Task<IReadOnlyList<(RoleType RoleType, Guid? TenantId, IReadOnlyCollection<Permission> Permissions)>> LoadGrantsAsync(CancellationToken cancellationToken = default)
    {
        if (db is null || !identity.IsAuthenticated) return [];

        var assignments = await (
            from assignment in db.RoleAssignments
            join role in db.Roles on assignment.RoleId equals role.Id
            join rolePermission in db.RolePermissions on role.Id equals rolePermission.RoleId
            join permission in db.Permissions on rolePermission.PermissionId equals permission.Id
            where assignment.PrincipalId == identity.ActorId && assignment.RevokedAt == null && role.Status == RoleStatus.Active
            select new { role.RoleType, role.TenantId, Permission = permission }
        ).ToListAsync(cancellationToken);

        return assignments
            .GroupBy(item => (item.RoleType, item.TenantId))
            .Select(group => (group.Key.RoleType, group.Key.TenantId, (IReadOnlyCollection<Permission>)group.Select(item => item.Permission).ToArray()))
            .ToArray();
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
