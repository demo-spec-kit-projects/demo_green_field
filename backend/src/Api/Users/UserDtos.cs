using Domain.Users;

namespace Api.Users;

public sealed record CreateUserRequest(string ExternalSubject, string Email, string DisplayName);
public sealed record UpdateUserRequest(string? DisplayName, UserStatus? Status);
public sealed record UserResponse(Guid Id, string ExternalSubject, string Email, string DisplayName, string Status, string Version);
public sealed record UserPageResponse(IReadOnlyList<UserResponse> Items, string? NextCursor);

public static class UserDtoMapping
{
    public static UserResponse ToResponse(User user) => new(user.Id, user.ExternalSubject, user.Email, user.DisplayName, user.Status.ToString().ToLowerInvariant(), user.Version.ToString());
}
