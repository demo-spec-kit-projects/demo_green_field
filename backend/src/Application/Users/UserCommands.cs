using Domain.Users;

namespace Application.Users;

public sealed record CreateUserCommand(Guid TenantId, string ExternalSubject, string Email, string DisplayName);

public sealed record UpdateUserCommand(Guid TenantId, Guid UserId, string? DisplayName, UserStatus? Status, long ExpectedVersion);

public sealed class UserOperationException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}
