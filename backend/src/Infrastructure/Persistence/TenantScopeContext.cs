namespace Infrastructure.Persistence;

public sealed class TenantScopeContext
{
    private readonly HashSet<Guid> tenantIds = [];

    public bool IsPlatformScope { get; private set; }
    public IReadOnlySet<Guid> TenantIds => tenantIds;

    public void SetPlatformScope()
    {
        tenantIds.Clear();
        IsPlatformScope = true;
    }

    public void SetTenantScope(IEnumerable<Guid> ids)
    {
        var values = ids.Where(id => id != Guid.Empty).Distinct().ToArray();
        if (values.Length == 0) throw new ArgumentException("At least one tenant is required.", nameof(ids));
        tenantIds.Clear();
        tenantIds.UnionWith(values);
        IsPlatformScope = false;
    }

    public bool Includes(Guid? tenantId) => IsPlatformScope || tenantId.HasValue && tenantIds.Contains(tenantId.Value);

    public string ToPostgresSetting() => string.Join(',', tenantIds);
}
