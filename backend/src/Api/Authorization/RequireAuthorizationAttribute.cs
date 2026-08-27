namespace Api.Authorization;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
public sealed class RequireAuthorizationAttribute(string resource, string action) : Attribute
{
    public string Resource { get; } = resource;
    public string Action { get; } = action;
}
