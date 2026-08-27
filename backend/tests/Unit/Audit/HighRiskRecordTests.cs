using Domain.Audit;

namespace Unit.Audit;

public sealed class HighRiskRecordTests
{
    [Fact]
    public void ChallengeCannotBeReplayed()
    {
        var now = DateTimeOffset.UtcNow;
        var challenge = new PendingHighRiskOperation(Guid.NewGuid(), Guid.NewGuid(), "role.grant", "hash", new HashSet<Guid> { Guid.NewGuid() }, Guid.NewGuid(), 1, now.AddMinutes(10));

        challenge.Use(now);

        Assert.Throws<InvalidOperationException>(() => challenge.Use(now));
    }
}
