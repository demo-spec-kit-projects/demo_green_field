using Domain.Common;

namespace Domain.Tenancy;

public enum TenantStatus
{
    Active,
    Suspended,
    Closed
}

public sealed class Tenant : Entity
{
    public Tenant(Guid id, string name) : base(id)
    {
        Name = NormalizeName(name);
    }

    public string Name { get; private set; }
    public TenantStatus Status { get; private set; } = TenantStatus.Active;

    public void Rename(string name)
    {
        Name = NormalizeName(name);
        UpdatedAt = DateTimeOffset.UtcNow;
        Version++;
    }

    public void ChangeStatus(TenantStatus status)
    {
        if (Status == TenantStatus.Closed && status != TenantStatus.Closed)
        {
            throw new InvalidOperationException("A closed tenant cannot be reopened.");
        }

        Status = status;
        UpdatedAt = DateTimeOffset.UtcNow;
        Version++;
    }

    private static string NormalizeName(string name) => string.IsNullOrWhiteSpace(name)
        ? throw new ArgumentException("Tenant name is required.", nameof(name))
        : name.Trim();
}
