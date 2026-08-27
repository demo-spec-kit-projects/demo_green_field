namespace Infrastructure.Audit;

public sealed class AuditOutboxRecord
{
    private AuditOutboxRecord() { }

    public AuditOutboxRecord(Guid eventId, string payload, DateTimeOffset occurredAt)
    {
        EventId = eventId;
        Payload = payload;
        OccurredAt = occurredAt;
    }

    public Guid EventId { get; private set; }
    public string Payload { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; private set; }
    public DateTimeOffset? PublishedAt { get; private set; }
}
