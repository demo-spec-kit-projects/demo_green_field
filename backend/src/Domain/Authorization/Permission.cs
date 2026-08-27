namespace Domain.Authorization;

public sealed record Permission(string Resource, string Action, string ScopeType, string ScopeValue)
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Key => $"{Resource}:{Action}:{ScopeType}:{ScopeValue}";
}

public static class PermissionDictionary
{
    private static readonly HashSet<string> Resources = ["users", "roles", "memberships", "audit"];
    private static readonly HashSet<string> Actions = ["read", "create", "update", "delete", "grant", "revoke", "export"];
    private static readonly HashSet<string> ScopeTypes = ["platform", "tenant", "resource"];

    public static bool TryCreate(string resource, string action, string scopeType, string scopeValue, out Permission? permission)
    {
        permission = null;
        if (string.IsNullOrWhiteSpace(resource) || string.IsNullOrWhiteSpace(action)
            || string.IsNullOrWhiteSpace(scopeType) || string.IsNullOrWhiteSpace(scopeValue)
            || resource.Contains('*') || action.Contains('*') || scopeType.Contains('*') || scopeValue.Contains('*')
            || !Resources.Contains(resource) || !Actions.Contains(action) || !ScopeTypes.Contains(scopeType))
        {
            return false;
        }

        permission = new Permission(resource, action, scopeType, scopeValue);
        return true;
    }

    public static IReadOnlyList<Permission> Validate(IEnumerable<Permission> permissions)
    {
        var values = permissions.ToArray();
        if (values.Length == 0 || values.Select(item => item.Key).Distinct(StringComparer.Ordinal).Count() != values.Length)
        {
            throw new ArgumentException("Permissions must be non-empty and unique.", nameof(permissions));
        }

        foreach (var permission in values)
        {
            if (!TryCreate(permission.Resource, permission.Action, permission.ScopeType, permission.ScopeValue, out _))
            {
                throw new ArgumentException("Permission is not in the dictionary.", nameof(permissions));
            }
        }

        if (values.GroupBy(item => item.ScopeType).Any(group => group.Count() > 1 && group.Any(item => item.Action == "grant") && group.Any(item => item.Action == "revoke")))
        {
            throw new ArgumentException("Grant and revoke permissions are mutually exclusive.", nameof(permissions));
        }

        return values;
    }
}
