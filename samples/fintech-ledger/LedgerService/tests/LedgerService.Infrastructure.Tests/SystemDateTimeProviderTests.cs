using LedgerService.Infrastructure.Services;
using Xunit;

namespace LedgerService.Infrastructure.Tests;

public sealed class SystemDateTimeProviderTests
{
    [Fact]
    public void UtcNow_ReturnsCurrentUtcTime()
    {
        var provider = new SystemDateTimeProvider();

        var before = DateTime.UtcNow;
        var value = provider.UtcNow;
        var after = DateTime.UtcNow;

        Assert.InRange(value, before, after);
    }
}
