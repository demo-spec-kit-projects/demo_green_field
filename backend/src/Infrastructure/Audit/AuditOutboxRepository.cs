using System.Text.Json;
using Domain.Audit;
using Infrastructure.Persistence;

namespace Infrastructure.Audit;

public sealed class AuditOutboxRepository(AppDbContext db)
{
    public void Add(AuditEvent auditEvent)
    {
        var payload = JsonSerializer.Serialize(new
        {
            auditEvent.EventId,
            auditEvent.ActorId,
            auditEvent.OccurredAt,
            auditEvent.Source,
            auditEvent.Action,
            auditEvent.TargetReference,
            Decision = auditEvent.Decision.ToString().ToLowerInvariant(),
            auditEvent.ReasonCode,
            auditEvent.Before,
            auditEvent.After
        });
        db.AuditOutbox.Add(new AuditOutboxRecord(auditEvent.EventId, payload, auditEvent.OccurredAt));
    }
}
