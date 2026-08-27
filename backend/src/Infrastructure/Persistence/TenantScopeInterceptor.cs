using Domain.Memberships;
using Domain.Roles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Infrastructure.Persistence;

public sealed class TenantScopeInterceptor(TenantScopeContext scope) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ValidateScope(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        ValidateScope(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void ValidateScope(DbContext? context)
    {
        if (context is null || scope.IsPlatformScope) return;

        foreach (var entry in context.ChangeTracker.Entries())
        {
            var tenantId = entry.Entity switch
            {
                TenantMembership membership => membership.TenantId,
                Role role => role.TenantId,
                Domain.Authorization.RoleAssignment assignment => assignment.TenantId,
                _ => null
            };

            if (tenantId.HasValue && !scope.Includes(tenantId))
            {
                throw new DbUpdateException("Tenant scope denied.");
            }
        }
    }
}
