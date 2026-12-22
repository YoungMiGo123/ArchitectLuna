using Xunit;

namespace LedgerService.Application.Tests;

public sealed class SmokeTests
{
    [Fact]
    public void ApplicationAssembly_Loads()
    {
        Assert.NotNull(typeof(LedgerService.Application.ApplicationDependencyInjection));
    }
}
