using Serilog;

namespace AutoWorkshop.Api.Common;

public static class LoggingExtensions
{
    /// <summary>
    /// Structured console logging via Serilog, configured from appsettings + DI-registered enrichers.
    /// writeToProviders also passes every event on to OpenTelemetry (see TelemetryExtensions).
    /// </summary>
    public static IHostBuilder UseApiLogging(this IHostBuilder host, IConfiguration configuration)
    {
        host.UseSerilog((context, services, loggerConfiguration) => loggerConfiguration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .WriteTo.Console(), writeToProviders: true);

        return host;
    }
}
