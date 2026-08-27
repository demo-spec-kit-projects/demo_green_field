using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Domain.Audit;
using Infrastructure.Persistence;

namespace Application.Common;

public sealed class IdempotencyConflictException(string message) : Exception(message);

public sealed class IdempotencyService
{
    private readonly ConcurrentDictionary<(Guid ActorId, string Operation, string Key), IdempotencyRecord> records = new();
    private readonly AppDbContext? db;

    public IdempotencyService(AppDbContext? db = null) => this.db = db;

    public IdempotencyRecord Begin(Guid actorId, string operationName, string key, string payload)
    {
        var requestHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload)));
        var record = new IdempotencyRecord(key, actorId, operationName, requestHash, DateTimeOffset.UtcNow, TimeSpan.FromMinutes(10));
        var identity = (actorId, operationName, key);
        if (db is not null)
        {
            var persisted = db.IdempotencyEntries.SingleOrDefault(item => item.ActorId == actorId && item.OperationName == operationName && item.Key == key);
            if (persisted is not null)
            {
                if (!string.Equals(persisted.RequestHash, requestHash, StringComparison.Ordinal)) throw new IdempotencyConflictException("Idempotency key was reused with a different payload.");
                var existingRecord = new IdempotencyRecord(key, actorId, operationName, requestHash, persisted.CreatedAt, persisted.ExpiresAt - persisted.CreatedAt);
                if (persisted.Status == "completed" && persisted.ResponseReference is not null) existingRecord.Complete(persisted.ResponseReference);
                return existingRecord;
            }

            db.IdempotencyEntries.Add(new IdempotencyEntry(actorId, operationName, key, requestHash, DateTimeOffset.UtcNow));
        }
        if (records.TryAdd(identity, record)) return record;

        var existing = records[identity];
        if (!string.Equals(existing.RequestHash, requestHash, StringComparison.Ordinal))
        {
            throw new IdempotencyConflictException("Idempotency key was reused with a different payload.");
        }

        return existing;
    }

    public void Complete(Guid actorId, string operationName, string key, string responseReference)
    {
        if (db is not null)
        {
            var entry = db.IdempotencyEntries.Single(item => item.ActorId == actorId && item.OperationName == operationName && item.Key == key);
            entry.Complete(responseReference);
        }
    }
}
