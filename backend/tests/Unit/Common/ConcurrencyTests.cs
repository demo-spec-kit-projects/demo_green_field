using Application.Common;

namespace Unit.Common;

public sealed class ConcurrencyTests
{
    [Fact]
    public void RejectsStaleVersion()
    {
        Assert.Throws<InvalidOperationException>(() => new ConcurrencyService().EnsureVersion(1, 2));
    }
}
