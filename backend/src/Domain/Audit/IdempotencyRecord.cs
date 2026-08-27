namespace Domain.Audit;

public enum IdempotencyStatus
{
    InProgress,
    Completed,
    Failed
}

public sealed class IdempotencyRecord
{
    public IdempotencyRecord(string key, Guid actorId, string operationName, string requestHash, DateTimeOffset now, TimeSpan ttl)
    {
        Key = string.IsNullOrWhiteSpace(key) ? throw new ArgumentException("Key is required.", nameof(key)) : key.Trim();
        ActorId = actorId == Guid.Empty ? throw new ArgumentException("Actor id is required.", nameof(actorId)) : actorId;
        OperationName = string.IsNullOrWhiteSpace(operationName) ? throw new ArgumentException("Operation is required.", nameof(operationName)) : operationName.Trim();
        RequestHash = string.IsNullOrWhiteSpace(requestHash) ? throw new ArgumentException("Request hash is required.", nameof(requestHash)) : requestHash.Trim();
        CreatedAt = now;
        ExpiresAt = now.Add(ttl);
    }

    public string Key { get; }
    public Guid ActorId { get; }
    public string OperationName { get; }
    public string RequestHash { get; }
    public IdempotencyStatus Status { get; private set; } = IdempotencyStatus.InProgress;
    public DateTimeOffset CreatedAt { get; }
    public DateTimeOffset ExpiresAt { get; }
    public string? ResponseReference { get; private set; }

    public void Complete(string responseReference)
    {
        if (Status != IdempotencyStatus.InProgress) throw new InvalidOperationException("Idempotency record is finalized.");
        Status = IdempotencyStatus.Completed;
        ResponseReference = responseReference;
    }
}
