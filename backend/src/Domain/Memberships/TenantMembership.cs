using Domain.Common;
using Domain.Users;

namespace Domain.Memberships;

public enum MembershipStatus
{
    Active,
    Suspended,
    Removed
}

public sealed class TenantMembership : Entity
{
    public TenantMembership(Guid id, Guid userId, Guid tenantId) : base(id)
    {
        UserId = userId == Guid.Empty ? throw new ArgumentException("User is required.", nameof(userId)) : userId;
        TenantId = tenantId == Guid.Empty ? throw new ArgumentException("Tenant is required.", nameof(tenantId)) : tenantId;
    }

    public Guid UserId { get; }
    public Guid TenantId { get; }
    public MembershipStatus Status { get; private set; } = MembershipStatus.Active;
    public DateTimeOffset? ValidFrom { get; private set; }
    public DateTimeOffset? ValidTo { get; private set; }
    public DateTimeOffset? RemovedAt { get; private set; }

    public bool IsUsable(User user, DateTimeOffset now)
    {
        return user.Status == UserStatus.Active
            && Status == MembershipStatus.Active
            && (!ValidFrom.HasValue || ValidFrom <= now)
            && (!ValidTo.HasValue || now <= ValidTo);
    }

    public void SetValidity(DateTimeOffset? validFrom, DateTimeOffset? validTo)
    {
        if (validFrom.HasValue && validTo.HasValue && validFrom > validTo)
        {
            throw new ArgumentException("Validity window is invalid.");
        }

        ValidFrom = validFrom;
        ValidTo = validTo;
        Touch();
    }

    public void ChangeStatus(MembershipStatus status)
    {
        if (Status == MembershipStatus.Removed && status != MembershipStatus.Removed)
        {
            throw new InvalidOperationException("A removed membership cannot be restored.");
        }

        Status = status;
        if (status == MembershipStatus.Removed)
        {
            RemovedAt = DateTimeOffset.UtcNow;
        }

        Touch();
    }

    private void Touch()
    {
        UpdatedAt = DateTimeOffset.UtcNow;
        Version++;
    }
}
