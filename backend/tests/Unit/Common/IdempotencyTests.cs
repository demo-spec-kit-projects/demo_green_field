using Application.Common;

namespace Unit.Common;

public sealed class IdempotencyTests
{
    [Fact]
    public void SameKeyAndPayloadReturnsSameRecord()
    {
        var service = new IdempotencyService();

        var first = service.Begin(Guid.NewGuid(), "user.update", "idempotency-key", "payload");
        var second = service.Begin(first.ActorId, "user.update", "idempotency-key", "payload");

        Assert.Same(first, second);
    }

    [Fact]
    public void SameKeyWithDifferentPayloadConflicts()
    {
        var service = new IdempotencyService();
        var actorId = Guid.NewGuid();
        service.Begin(actorId, "user.update", "idempotency-key", "payload-a");

        Assert.Throws<IdempotencyConflictException>(() => service.Begin(actorId, "user.update", "idempotency-key", "payload-b"));
    }
}
