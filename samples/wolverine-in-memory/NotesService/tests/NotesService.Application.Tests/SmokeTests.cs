using Xunit;

namespace NotesService.Application.Tests;

public sealed class SmokeTests
{
    [Fact]
    public void ApplicationAssembly_Loads()
    {
        Assert.NotNull(typeof(NotesService.Application.ApplicationDependencyInjection));
    }
}
