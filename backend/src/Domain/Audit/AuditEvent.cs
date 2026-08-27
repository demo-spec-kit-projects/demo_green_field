namespace Domain.Audit;

public enum AuditDecision
{
    Allowed,
    Denied,
    Failed
}

public sealed class AuditEvent
{
    private static readonly HashSet<string> AllowedEvidenceFields = ["status", "displayName", "roleIds", "tenantScope", "version"];

    public AuditEvent(Guid eventId, Guid actorId, string source, string action, string targetReference, AuditDecision decision, string reasonCode, IReadOnlyDictionary<string, object?>? before = null, IReadOnlyDictionary<string, object?>? after = null)
    {
        EventId = eventId == Guid.Empty ? throw new ArgumentException("Event id is required.", nameof(eventId)) : eventId;
        ActorId = actorId == Guid.Empty ? throw new ArgumentException("Actor id is required.", nameof(actorId)) : actorId;
        Source = Required(source, nameof(source));
        Action = Required(action, nameof(action));
        TargetReference = Required(targetReference, nameof(targetReference));
        ReasonCode = Required(reasonCode, nameof(reasonCode));
        Decision = decision;
        OccurredAt = DateTimeOffset.UtcNow;
        Before = Redact(before);
        After = Redact(after);
    }

    public Guid EventId { get; }
    public Guid ActorId { get; }
    public DateTimeOffset OccurredAt { get; }
    public string Source { get; }
    public string Action { get; }
    public string TargetReference { get; }
    public AuditDecision Decision { get; }
    public string ReasonCode { get; }
    public IReadOnlyDictionary<string, object?> Before { get; }
    public IReadOnlyDictionary<string, object?> After { get; }

    private static IReadOnlyDictionary<string, object?> Redact(IReadOnlyDictionary<string, object?>? values)
    {
        return values is null
            ? new Dictionary<string, object?>()
            : values.Where(item => AllowedEvidenceFields.Contains(item.Key)).ToDictionary(item => item.Key, item => item.Value);
    }

    private static string Required(string value, string parameterName) => string.IsNullOrWhiteSpace(value)
        ? throw new ArgumentException("Value is required.", parameterName)
        : value.Trim();
}
