using System.Security.Claims;
using Infrastructure.Identity;

namespace Unit.Identity;

public sealed class IdentityContextTests
{
    [Fact]
    public void AnonymousIdentityCannotManage()
    {
        Assert.False(IdentityContext.Anonymous().CanManage(DateTimeOffset.UtcNow));
    }

    [Fact]
    public void NonAdministrativeIdentityCannotManage()
    {
        var principal = Principal("reader", mfa: true);

        Assert.False(IdentityContext.FromClaims(principal).CanManage(DateTimeOffset.UtcNow));
    }

    [Fact]
    public void AdministrativeIdentityWithoutMfaCannotManage()
    {
        var principal = Principal("platform_admin", mfa: false);

        Assert.False(IdentityContext.FromClaims(principal).CanManage(DateTimeOffset.UtcNow));
    }

    [Fact]
    public void MapsAdministrativeMfaClaims()
    {
        var principal = Principal("tenant_admin", mfa: true);
        var identity = IdentityContext.FromClaims(principal);

        Assert.True(identity.IsAdministrative);
        Assert.True(identity.MfaAuthenticated);
        Assert.True(identity.CanManage(DateTimeOffset.UtcNow));
    }

    private static ClaimsPrincipal Principal(string role, bool mfa)
    {
        var claims = new List<Claim>
        {
            new("sub", Guid.NewGuid().ToString()),
            new(ClaimTypes.Role, role)
        };
        if (mfa) claims.Add(new("amr", "mfa"));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "oidc"));
    }
}
