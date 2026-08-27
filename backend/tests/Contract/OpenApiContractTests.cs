namespace Contract;

public sealed class OpenApiContractTests
{
    [Fact]
    public void ContractContainsRequiredManagementPathsAndHeaders()
    {
        var contractPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../specs/001-user-access-management/contracts/openapi.yaml"));
        var contract = File.ReadAllText(contractPath);

        Assert.Contains("/tenants/{tenantId}/users", contract);
        Assert.Contains("/tenants/{tenantId}/memberships", contract);
        Assert.Contains("/tenants/{tenantId}/roles", contract);
        Assert.Contains("/audit-events", contract);
        Assert.Contains("Idempotency-Key", contract);
        Assert.Contains("X-Reauth-Token", contract);
        Assert.Contains("application/problem+json", contract);
    }
}
