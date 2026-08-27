using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Domain.Audit;

namespace Application.Common;

public sealed class IdempotencyConflictException(string message) : Exception(message);

public sealed class IdempotencyService
{
    private readonly ConcurrentDictionary<(Guid ActorId, string Operation, string Key), IdempotencyRecord> records = new();

    public IdempotencyRecord Begin(Guid actorId, string operationName, string key, string payload)
    {
        var requestHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
        var record = new IdempotencyRecord(key, actorId, operationName, requestHash, DateTimeOffset.UtcNow, TimeSpan.FromMinutes(10));
        var identity = (actorId, operationName, key);
        if (records.TryAdd(identity, record)) return record;

        var existing = records[identity];
        if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
        {
            throw new IdempotencyConflictException("Idempotency key was reused with a different payload.");
        }

        return existing;
    }
}
