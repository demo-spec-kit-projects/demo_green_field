using Domain.Audit;

namespace Unit.Audit;

public sealed class AuditEventTests
{
    [Fact]
    public void KeepsOnlyApprovedEvidenceFields()
    {
        var values = new Dictionary<string, object?>
        {
            ["status"] = "active",
            ["password"] = "secret",
            ["token"] = "token-value"
        };

        var audit = new AuditEvent(Guid.NewGuid(), Guid.NewGuid(), "api", "user.update", "user-1", AuditDecision.Allowed, "ok", values, values);

        Assert.Contains("status", audit.Before.Keys);
        Assert.DoesNotContain("password", audit.Before.Keys);
        Assert.DoesNotContain("token", audit.After.Keys);
    }

    [Fact]
    public void RequiresAuditIdentityAndTarget()
    {
        Assert.Throws<ArgumentException>(() => new AuditEvent(Guid.NewGuid(), Guid.Empty, "api", "user.update", "user-1", AuditDecision.Denied, "forbidden"));
    }
}
