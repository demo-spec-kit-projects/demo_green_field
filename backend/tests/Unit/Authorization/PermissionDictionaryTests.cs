using Domain.Authorization;

namespace Unit.Authorization;

public sealed class PermissionDictionaryTests
{
    [Theory]
    [InlineData("unknown", "read", "tenant", "tenant-a")]
    [InlineData("users", "unknown", "tenant", "tenant-a")]
    [InlineData("users", "read", "tenant", "*")]
    [InlineData("users", "read", "unknown", "tenant-a")]
    public void RejectsUnknownWildcardOrInvalidPermission(string resource, string action, string scopeType, string scopeValue)
    {
        Assert.False(PermissionDictionary.TryCreate(resource, action, scopeType, scopeValue, out _));
    }

    [Fact]
    public void RejectsDuplicatePermissions()
    {
        var permission = new Permission("users", "read", "tenant", "tenant-a");

        Assert.Throws<ArgumentException>(() => PermissionDictionary.Validate([permission, permission]));
    }

    [Fact]
    public void RejectsMutuallyExclusiveGrantAndRevoke()
    {
        var permissions = new[]
        {
            new Permission("users", "grant", "tenant", "tenant-a"),
            new Permission("users", "revoke", "tenant", "tenant-a")
        };

        Assert.Throws<ArgumentException>(() => PermissionDictionary.Validate(permissions));
    }
}
