using Xunit;

namespace EventsApi.Application.Tests;

public sealed class SmokeTests
{
    [Fact]
    public void ApplicationAssembly_Loads()
    {
        Assert.NotNull(typeof(EventsApi.Application.ApplicationDependencyInjection));
    }
}
