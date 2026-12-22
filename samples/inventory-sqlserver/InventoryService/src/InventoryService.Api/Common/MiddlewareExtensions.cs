using Serilog;

namespace InventoryService.Api.Common;

public static class MiddlewareExtensions
{
    public static WebApplication UseApiMiddleware(this WebApplication app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();

        // Every error is RFC 7807 Problem Details: unhandled exceptions through
        // ProblemDetailsExceptionHandler, bare error status codes (404 for an unknown route,
        // 405, ...) through the status code pages.
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        app.UseSerilogRequestLogging();

        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        return app;
    }
}
