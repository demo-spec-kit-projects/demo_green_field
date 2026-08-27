namespace Application.Common;

public sealed class ConcurrencyService
{
    public void EnsureVersion(long expectedVersion, long currentVersion)
    {
        if (expectedVersion != currentVersion)
        {
            throw new InvalidOperationException("The resource version is stale.");
        }
    }
}
