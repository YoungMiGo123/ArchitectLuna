using Xunit;

namespace ApprovalsService.Application.Tests;

public sealed class SmokeTests
{
    [Fact]
    public void ApplicationAssembly_Loads()
    {
        Assert.NotNull(typeof(ApprovalsService.Application.ApplicationDependencyInjection));
    }
}
