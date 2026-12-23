using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace AutoWorkshop.Api.Common;

public static class TelemetryExtensions
{
    /// <summary>
    /// OpenTelemetry logs, metrics and traces for incoming requests, outgoing HTTP calls and the
    /// .NET runtime. They are sent wherever the standard OTEL_EXPORTER_OTLP_ENDPOINT setting points
    /// (the Aspire AppHost sets it; so can any collector); without it nothing is exported.
    /// OTEL_SERVICE_NAME names the service.
    /// </summary>
    public static WebApplicationBuilder AddApiTelemetry(this WebApplicationBuilder builder)
    {
        // Serilog (UseApiLogging) writes the console; OpenTelemetry is the only other log provider.
        builder.Logging.ClearProviders();
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        var telemetry = builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics => metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation())
            .WithTracing(tracing => tracing
                .AddSource(builder.Environment.ApplicationName)
                // Health probes run every few seconds and would drown out real requests.
                .AddAspNetCoreInstrumentation(options =>
                    options.Filter = context => !context.Request.Path.StartsWithSegments("/health"))
                .AddHttpClientInstrumentation());

        if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
        {
            telemetry.UseOtlpExporter();
        }

        return builder;
    }
}
