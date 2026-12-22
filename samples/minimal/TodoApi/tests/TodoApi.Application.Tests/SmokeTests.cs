using Xunit;

namespace TodoApi.Application.Tests;

public sealed class SmokeTests
{
    [Fact]
    public void ApplicationAssembly_Loads()
    {
        Assert.NotNull(typeof(TodoApi.Application.ApplicationDependencyInjection));
    }
}
