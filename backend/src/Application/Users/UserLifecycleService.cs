using Application.Audit;
using Application.Authorization;
using Application.Common;
using Domain.Audit;
using Domain.Memberships;
using Domain.Tenancy;
using Domain.Users;
using Infrastructure.Identity;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Application.Users;

public sealed class UserLifecycleService(
    AppDbContext db,
    IdentityContext identity,
    AuthorizationEvaluator authorization,
    CommandTransaction transaction,
    IdempotencyService idempotency,
    ConcurrencyService concurrency,
    AuditWriter audit)
{
    public Task<User> CreateAsync(CreateUserCommand command, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        return transaction.ExecuteAsync(async cancellationToken =>
        {
            await EnsureAllowed(command.TenantId, "create", cancellationToken);
            var tenant = await db.Tenants.SingleOrDefaultAsync(item => item.Id == command.TenantId, cancellationToken)
                ?? throw new UserOperationException(ErrorCodes.NotFound, "Tenant is not visible.");
            if (tenant.Status != TenantStatus.Active) throw new UserOperationException(ErrorCodes.Validation, "Tenant is not active.");

            var idempotencyRecord = idempotency.Begin(identity.ActorId, "user.create", idempotencyKey, $"{command.TenantId}|{command.ExternalSubject}|{command.Email}|{command.DisplayName}");
            if (idempotencyRecord.ResponseReference is not null && Guid.TryParse(idempotencyRecord.ResponseReference, out var existingUserId))
                return await db.Users.SingleAsync(item => item.Id == existingUserId, cancellationToken);
            if (await db.Users.AnyAsync(item => item.Email == command.Email.Trim().ToLowerInvariant(), cancellationToken))
                throw new UserOperationException(ErrorCodes.Conflict, "Email is already in use.");

            var user = new User(Guid.NewGuid(), command.ExternalSubject, command.Email, command.DisplayName);
            db.Users.Add(user);
            db.TenantMemberships.Add(new TenantMembership(Guid.NewGuid(), user.Id, command.TenantId));
            WriteAudit("user.create", user.Id, AuditDecision.Allowed, "ok", null, user);
            idempotency.Complete(identity.ActorId, "user.create", idempotencyKey, user.Id.ToString());
            return user;
        }, cancellationToken);
    }

    public async Task<User> GetAsync(Guid tenantId, Guid userId, CancellationToken cancellationToken = default)
    {
        await EnsureAllowed(tenantId, "read", cancellationToken);
        return await db.Users.SingleOrDefaultAsync(item => item.Id == userId && db.TenantMemberships.Any(membership => membership.UserId == userId && membership.TenantId == tenantId), cancellationToken)
            ?? throw new UserOperationException(ErrorCodes.NotFound, "User is not visible.");
    }

    public async Task<(IReadOnlyList<User> Items, string? NextCursor)> ListAsync(Guid tenantId, string? cursor, int pageSize, string? search, UserStatus? status, CancellationToken cancellationToken = default)
    {
        await EnsureAllowed(tenantId, "read", cancellationToken);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var query = db.Users.Where(user => db.TenantMemberships.Any(membership => membership.UserId == user.Id && membership.TenantId == tenantId));
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(user => user.Email.Contains(search) || user.DisplayName.Contains(search));
        if (status.HasValue) query = query.Where(user => user.Status == status.Value);
        var users = await query.OrderBy(user => user.CreatedAt).ThenBy(user => user.Id).Take(pageSize + 1).ToListAsync(cancellationToken);
        var hasNext = users.Count > pageSize;
        if (hasNext) users.RemoveAt(pageSize);
        return (users, hasNext && users.Count > 0 ? Convert.ToBase64String(users[^1].Id.ToByteArray()) : null);
    }

    public Task<User> UpdateAsync(UpdateUserCommand command, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        return transaction.ExecuteAsync(async cancellationToken =>
        {
            await EnsureAllowed(command.TenantId, "update", cancellationToken);
            var user = await GetVisibleUser(command.TenantId, command.UserId, cancellationToken);
            concurrency.EnsureVersion(command.ExpectedVersion, user.Version);
            idempotency.Begin(identity.ActorId, "user.update", idempotencyKey, $"{command.TenantId}|{command.UserId}|{command.DisplayName}|{command.Status}|{command.ExpectedVersion}");
            var before = Snapshot(user);
            if (command.DisplayName is not null) user.UpdateProfile(user.Email, command.DisplayName);
            if (command.Status.HasValue) user.TransitionTo(command.Status.Value);
            WriteAudit("user.update", user.Id, AuditDecision.Allowed, "ok", before, user);
            idempotency.Complete(identity.ActorId, "user.update", idempotencyKey, user.Id.ToString());
            return user;
        }, cancellationToken);
    }

    public Task RemoveAsync(Guid tenantId, Guid userId, long expectedVersion, string idempotencyKey, CancellationToken cancellationToken = default)
    {
        return transaction.ExecuteAsync(async cancellationToken =>
        {
            await EnsureAllowed(tenantId, "delete", cancellationToken);
            var user = await GetVisibleUser(tenantId, userId, cancellationToken);
            concurrency.EnsureVersion(expectedVersion, user.Version);
            idempotency.Begin(identity.ActorId, "user.delete", idempotencyKey, $"{tenantId}|{userId}|{expectedVersion}");
            var before = Snapshot(user);
            user.TransitionTo(UserStatus.Removed);
            WriteAudit("user.delete", user.Id, AuditDecision.Allowed, "ok", before, user);
            idempotency.Complete(identity.ActorId, "user.delete", idempotencyKey, user.Id.ToString());
            return user;
        }, cancellationToken);
    }

    private async Task<User> GetVisibleUser(Guid tenantId, Guid userId, CancellationToken cancellationToken)
    {
        return await db.Users.SingleOrDefaultAsync(item => item.Id == userId && db.TenantMemberships.Any(membership => membership.UserId == userId && membership.TenantId == tenantId), cancellationToken)
            ?? throw new UserOperationException(ErrorCodes.NotFound, "User is not visible.");
    }

    private async Task EnsureAllowed(Guid tenantId, string action, CancellationToken cancellationToken)
    {
        var grants = await authorization.LoadGrantsAsync(cancellationToken);
        if (!authorization.IsAllowed(new AuthorizationRequest("users", action, tenantId), grants))
            throw new UserOperationException(ErrorCodes.Forbidden, "Access denied.");
    }

    private void WriteAudit(string action, Guid userId, AuditDecision decision, string reason, IReadOnlyDictionary<string, object?>? before, User after)
    {
        audit.Write(new AuditEvent(Guid.NewGuid(), identity.ActorId, "api", action, userId.ToString(), decision, reason, before, Snapshot(after)));
    }

    private static IReadOnlyDictionary<string, object?> Snapshot(User user) => new Dictionary<string, object?>
    {
        ["displayName"] = user.DisplayName,
        ["status"] = user.Status.ToString().ToLowerInvariant(),
        ["version"] = user.Version
    };
}
