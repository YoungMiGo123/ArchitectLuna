using Xunit;

namespace AutoWorkshop.Application.Tests;

public sealed class SmokeTests
{
    [Fact]
    public void ApplicationAssembly_Loads()
    {
        Assert.NotNull(typeof(AutoWorkshop.Application.ApplicationDependencyInjection));
    }
}
