namespace Domain.Authorization;

public sealed class RoleAssignment
{
    private RoleAssignment()
    {
        GrantReason = string.Empty;
    }

    public RoleAssignment(Guid id, Guid principalId, Guid roleId, Guid? tenantId, Guid grantedBy, string grantReason)
    {
        Id = id == Guid.Empty ? throw new ArgumentException("Id is required.", nameof(id)) : id;
        PrincipalId = principalId == Guid.Empty ? throw new ArgumentException("Principal is required.", nameof(principalId)) : principalId;
        RoleId = roleId == Guid.Empty ? throw new ArgumentException("Role is required.", nameof(roleId)) : roleId;
        if (tenantId == Guid.Empty || grantedBy == Guid.Empty || string.IsNullOrWhiteSpace(grantReason))
        {
            throw new ArgumentException("Assignment scope and reason are required.");
        }

        TenantId = tenantId;
        GrantedBy = grantedBy;
        GrantReason = grantReason.Trim();
        CreatedAt = DateTimeOffset.UtcNow;
        Version = 1;
    }

    public Guid Id { get; }
    public Guid PrincipalId { get; }
    public Guid RoleId { get; }
    public Guid? TenantId { get; }
    public Guid GrantedBy { get; }
    public string GrantReason { get; }
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public long Version { get; private set; }

    public void Revoke()
    {
        RevokedAt ??= DateTimeOffset.UtcNow;
        Version++;
    }
}
