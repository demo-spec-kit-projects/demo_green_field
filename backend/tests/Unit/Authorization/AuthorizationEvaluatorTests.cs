using Application.Authorization;
using Domain.Authorization;
using Domain.Roles;
using Infrastructure.Identity;
using System.Security.Claims;

namespace Unit.Authorization;

public sealed class AuthorizationEvaluatorTests
{
    [Fact]
    public void TenantGrantAllowsOnlyMatchingTenant()
    {
        var identity = CreateIdentity("tenant_admin");
        var evaluator = new AuthorizationEvaluator(identity);
        var tenantId = Guid.NewGuid();
        var permission = new Permission("users", "read", "tenant", tenantId.ToString());
        var grants = new[] { (RoleType.Tenant, (Guid?)tenantId, (IReadOnlyCollection<Permission>)[permission]) };

        Assert.True(evaluator.IsAllowed(new AuthorizationRequest("users", "read", tenantId), grants));
        Assert.False(evaluator.IsAllowed(new AuthorizationRequest("users", "read", Guid.NewGuid()), grants));
    }

    [Fact]
    public void ReadPermissionDeniesWrite()
    {
        var identity = CreateIdentity("tenant_admin");
        var evaluator = new AuthorizationEvaluator(identity);
        var tenantId = Guid.NewGuid();
        var permission = new Permission("users", "read", "tenant", tenantId.ToString());

        IReadOnlyCollection<Permission> permissions = [permission];
        Assert.False(evaluator.IsAllowed(new AuthorizationRequest("users", "update", tenantId), [(RoleType.Tenant, tenantId, permissions)]));
    }

    private static IdentityContext CreateIdentity(string role)
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity([
            new Claim("sub", Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, role),
            new Claim("amr", "mfa")
        ], "oidc"));
        return IdentityContext.FromClaims(principal);
    }
}
