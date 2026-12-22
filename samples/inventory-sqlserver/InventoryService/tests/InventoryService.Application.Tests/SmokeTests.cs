using Xunit;

namespace InventoryService.Application.Tests;

public sealed class SmokeTests
{
    [Fact]
    public void ApplicationAssembly_Loads()
    {
        Assert.NotNull(typeof(InventoryService.Application.ApplicationDependencyInjection));
    }
}
