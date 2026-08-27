using Infrastructure.Identity;
using Infrastructure.Persistence;

namespace Api.Middleware;

public sealed class TenantScopeMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, TenantScopeContext scope, IdentityContext identity)
    {
        var routeTenantId = Guid.TryParse(context.Request.RouteValues["tenantId"]?.ToString(), out var parsedRouteTenantId) ? parsedRouteTenantId : (Guid?)null;
        if (routeTenantId.HasValue)
        {
            scope.SetTenantScope([routeTenantId.Value]);
        }
        else if (identity.Roles.Contains(AdministrativeRole.PlatformAdmin) && context.Request.Query.ContainsKey("tenantIds"))
        {
            var tenantIds = context.Request.Query["tenantIds"].ToString()
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Where(value => Guid.TryParse(value, out _))
                .Select(Guid.Parse)
                .ToArray();
            if (tenantIds.Length > 0) scope.SetTenantScope(tenantIds);
            else scope.SetPlatformScope();
        }
        else if (identity.Roles.Contains(AdministrativeRole.PlatformAdmin) || identity.Roles.Contains(AdministrativeRole.SystemAdmin))
        {
            scope.SetPlatformScope();
        }
        else
        {
            var tenantIds = context.User.FindAll("tenant_id")
                .Concat(context.User.FindAll("tenant_ids"))
                .SelectMany(claim => claim.Value.Split(',', StringSplitOptions.RemoveEmptyEntries))
                .Where(value => Guid.TryParse(value, out _))
                .Select(Guid.Parse)
                .ToArray();
            if (tenantIds.Length > 0) scope.SetTenantScope(tenantIds);
        }

        await next(context);
    }
}
