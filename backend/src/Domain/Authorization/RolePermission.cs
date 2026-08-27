namespace Domain.Authorization;

public sealed record RolePermission(Guid RoleId, Permission Permission)
{
	private RolePermission() : this(Guid.Empty, new Permission("users", "read", "tenant", "design-time"))
	{
	}

	public Guid Id { get; init; } = Guid.NewGuid();
	public Guid PermissionId { get; private set; } = Permission.Id;
}
