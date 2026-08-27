namespace Infrastructure.Persistence;

public sealed class IdempotencyEntry
{
    private IdempotencyEntry() { }

    public IdempotencyEntry(Guid actorId, string operationName, string key, string requestHash, DateTimeOffset createdAt)
    {
        ActorId = actorId;
        OperationName = operationName;
        Key = key;
        RequestHash = requestHash;
        CreatedAt = createdAt;
        ExpiresAt = createdAt.AddMinutes(10);
        Status = "in_progress";
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid ActorId { get; private set; }
    public string OperationName { get; private set; } = string.Empty;
    public string Key { get; private set; } = string.Empty;
    public string RequestHash { get; private set; } = string.Empty;
    public string Status { get; private set; } = string.Empty;
    public string? ResponseReference { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }

    public void Complete(string responseReference)
    {
        Status = "completed";
        ResponseReference = responseReference;
    }
}
