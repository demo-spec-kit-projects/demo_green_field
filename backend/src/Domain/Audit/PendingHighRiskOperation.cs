namespace Domain.Audit;

public sealed class PendingHighRiskOperation
{
    public PendingHighRiskOperation(Guid id, Guid actorId, string operationName, string canonicalPayloadHash, IReadOnlySet<Guid> tenantScope, Guid targetReference, long expectedVersion, DateTimeOffset expiresAt)
    {
        Id = id == Guid.Empty ? throw new ArgumentException("Id is required.", nameof(id)) : id;
        ActorId = actorId == Guid.Empty ? throw new ArgumentException("Actor id is required.", nameof(actorId)) : actorId;
        OperationName = string.IsNullOrWhiteSpace(operationName) ? throw new ArgumentException("Operation is required.", nameof(operationName)) : operationName.Trim();
        CanonicalPayloadHash = string.IsNullOrWhiteSpace(canonicalPayloadHash) ? throw new ArgumentException("Payload hash is required.", nameof(canonicalPayloadHash)) : canonicalPayloadHash.Trim();
        TenantScope = tenantScope.Count == 0 ? throw new ArgumentException("Tenant scope is required.", nameof(tenantScope)) : tenantScope;
        TargetReference = targetReference == Guid.Empty ? throw new ArgumentException("Target is required.", nameof(targetReference)) : targetReference;
        ExpectedVersion = expectedVersion;
        ExpiresAt = expiresAt;
    }

    public Guid Id { get; }
    public Guid ActorId { get; }
    public string OperationName { get; }
    public string CanonicalPayloadHash { get; }
    public IReadOnlySet<Guid> TenantScope { get; }
    public Guid TargetReference { get; }
    public long ExpectedVersion { get; }
    public DateTimeOffset ExpiresAt { get; }
    public DateTimeOffset? UsedAt { get; private set; }

    public void Use(DateTimeOffset now)
    {
        if (UsedAt.HasValue || now >= ExpiresAt) throw new InvalidOperationException("Challenge is expired or already used.");
        UsedAt = now;
    }
}
