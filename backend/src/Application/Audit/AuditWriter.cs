using Domain.Audit;
using Infrastructure.Audit;

namespace Application.Audit;

public sealed class AuditWriter(AuditOutboxRepository outbox)
{
    public void Write(AuditEvent auditEvent) => outbox.Add(auditEvent);
}
