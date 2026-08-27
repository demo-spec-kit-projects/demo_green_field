using Domain.Roles;
using Domain.Tenancy;
using Domain.Users;

namespace Unit.Fixtures;

public sealed class AuthorizationFixture
{
    public Tenant TenantA { get; } = new(Guid.NewGuid(), "Tenant A");
    public Tenant TenantB { get; } = new(Guid.NewGuid(), "Tenant B");
    public User PlatformAdmin { get; } = NewUser("platform-admin");
    public User TenantAdmin { get; } = NewUser("tenant-admin");
    public User SystemAdmin { get; } = NewUser("system-admin");
    public User RegularUser { get; } = NewUser("regular-user");
    public Role TenantRoleA { get; }

    public AuthorizationFixture()
    {
        TenantRoleA = new Role(Guid.NewGuid(), "Tenant Reader", RoleType.Tenant, TenantA.Id);
    }

    private static User NewUser(string subject) => new(Guid.NewGuid(), subject, $"{subject}@example.com", subject);
}
