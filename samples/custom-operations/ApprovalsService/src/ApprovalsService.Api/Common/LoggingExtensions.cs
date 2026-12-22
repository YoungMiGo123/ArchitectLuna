using Serilog;

namespace ApprovalsService.Api.Common;

public static class LoggingExtensions
{
    /// <summary>Structured console logging via Serilog, configured from appsettings + DI-registered enrichers.</summary>
    public static IHostBuilder UseApiLogging(this IHostBuilder host, IConfiguration configuration)
    {
        host.UseSerilog((context, services, loggerConfiguration) => loggerConfiguration
            .ReadFrom.Configuration(context.Configuration)
            .ReadFrom.Services(services)
            .Enrich.FromLogContext()
            .WriteTo.Console());

        return host;
    }
}
