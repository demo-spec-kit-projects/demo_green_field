using Domain.Common;

namespace Domain.Roles;

public enum RoleType
{
    Platform,
    Tenant,
    System
}

public enum RoleStatus
{
    Active,
    Disabled,
    Removed
}

public sealed class Role : Entity
{
    public Role(Guid id, string name, RoleType roleType, Guid? tenantId = null) : base(id)
    {
        if (roleType == RoleType.Tenant && (!tenantId.HasValue || tenantId.Value == Guid.Empty))
        {
            throw new ArgumentException("Tenant roles require a tenant.", nameof(tenantId));
        }

        if (roleType != RoleType.Tenant && tenantId.HasValue)
        {
            throw new ArgumentException("Only tenant roles may have a tenant.", nameof(tenantId));
        }

        Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Role name is required.", nameof(name)) : name.Trim();
        RoleType = roleType;
        TenantId = tenantId;
    }

    public string Name { get; }
    public RoleType RoleType { get; }
    public Guid? TenantId { get; }
    public RoleStatus Status { get; private set; } = RoleStatus.Active;

    public void ChangeStatus(RoleStatus status)
    {
        if (Status == RoleStatus.Removed && status != RoleStatus.Removed)
        {
            throw new InvalidOperationException("A removed role cannot be restored.");
        }

        Status = status;
        UpdatedAt = DateTimeOffset.UtcNow;
        Version++;
    }
}
