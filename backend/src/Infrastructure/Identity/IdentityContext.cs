using System.Security.Claims;

namespace Infrastructure.Identity;

public enum AdministrativeRole
{
    PlatformAdmin,
    TenantAdmin,
    SystemAdmin
}

public sealed class IdentityContext
{
    private IdentityContext(Guid actorId, IReadOnlySet<AdministrativeRole> roles, bool mfaAuthenticated, DateTimeOffset? reauthenticatedAt)
    {
        ActorId = actorId;
        Roles = roles;
        MfaAuthenticated = mfaAuthenticated;
        ReauthenticatedAt = reauthenticatedAt;
    }

    public Guid ActorId { get; }
    public IReadOnlySet<AdministrativeRole> Roles { get; }
    public bool IsAuthenticated => ActorId != Guid.Empty;
    public bool MfaAuthenticated { get; }
    public DateTimeOffset? ReauthenticatedAt { get; }
    public bool IsAdministrative => Roles.Count > 0;
    public bool IsReauthenticated(DateTimeOffset now, TimeSpan ttl) => ReauthenticatedAt.HasValue && now - ReauthenticatedAt.Value <= ttl;

    public static IdentityContext FromClaims(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true)
        {
            return Anonymous();
        }

        var actorId = Guid.TryParse(ClaimValue(principal, ClaimTypes.NameIdentifier) ?? ClaimValue(principal, "sub"), out var parsed)
            ? parsed
            : Guid.Empty;
        var roles = principal.FindAll(ClaimTypes.Role)
            .Concat(principal.FindAll("role"))
            .Select(item => item.Value.ToLowerInvariant() switch
            {
                "platform_admin" => AdministrativeRole.PlatformAdmin,
                "tenant_admin" => AdministrativeRole.TenantAdmin,
                "system_admin" => AdministrativeRole.SystemAdmin,
                _ => (AdministrativeRole?)null
            })
            .Where(item => item.HasValue)
            .Select(item => item!.Value)
            .ToHashSet();
        var mfa = string.Equals(ClaimValue(principal, "amr"), "mfa", StringComparison.OrdinalIgnoreCase)
            || principal.FindAll("amr").Any(item => string.Equals(item.Value, "mfa", StringComparison.OrdinalIgnoreCase));
        DateTimeOffset? reauthenticatedAt = DateTimeOffset.TryParse(ClaimValue(principal, "reauthenticated_at"), out var reauth)
            ? reauth
            : null;

        return new IdentityContext(actorId, roles, mfa, reauthenticatedAt);
    }

    public bool CanManage(DateTimeOffset now)
    {
        return IsAuthenticated && IsAdministrative && MfaAuthenticated;
    }

    public static IdentityContext Anonymous() => new(Guid.Empty, new HashSet<AdministrativeRole>(), false, null);

    private static string? ClaimValue(ClaimsPrincipal principal, string claimType) => principal.FindFirst(claimType)?.Value;
}
