using Infrastructure.Persistence;

namespace Unit.Persistence;

public sealed class TenantScopeTests
{
    [Fact]
    public void TenantScopeIsDefaultDenyUntilExplicitlySet()
    {
        var scope = new TenantScopeContext();

        Assert.False(scope.IsPlatformScope);
        Assert.False(scope.Includes(Guid.NewGuid()));
    }

    [Fact]
    public void TenantScopeAcceptsOnlyExplicitTenants()
    {
        var tenantId = Guid.NewGuid();
        var scope = new TenantScopeContext();
        scope.SetTenantScope([tenantId]);

        Assert.True(scope.Includes(tenantId));
        Assert.False(scope.Includes(Guid.NewGuid()));
        Assert.False(scope.Includes(null));
    }
}
