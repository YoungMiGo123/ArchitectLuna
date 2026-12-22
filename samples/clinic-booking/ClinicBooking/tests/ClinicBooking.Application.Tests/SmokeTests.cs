using Xunit;

namespace ClinicBooking.Application.Tests;

public sealed class SmokeTests
{
    [Fact]
    public void ApplicationAssembly_Loads()
    {
        Assert.NotNull(typeof(ClinicBooking.Application.ApplicationDependencyInjection));
    }
}
