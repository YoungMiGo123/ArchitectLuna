using Xunit;

namespace BillingService.Application.Tests;

public sealed class SmokeTests
{
    [Fact]
    public void ApplicationAssembly_Loads()
    {
        Assert.NotNull(typeof(BillingService.Application.ApplicationDependencyInjection));
    }
}
