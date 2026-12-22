using System.Data.Common;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace CatalogService.Api.Tests;

/// <summary>
/// A test that starts the app, which needs its database. Without one the test is reported as
/// skipped, with the reason. The address is the one the app uses: ConnectionStrings__Default, or
/// else the Api's appsettings.Development.json. In CI, start a database so that these tests run.
/// </summary>
public sealed class DatabaseFactAttribute : FactAttribute
{
    public DatabaseFactAttribute([CallerFilePath] string testFile = "")
    {
        var api = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(testFile)!, "..", "..", "src", "CatalogService.Api"));
        var connectionString = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(api, "appsettings.Development.json"), optional: true)
            .AddEnvironmentVariables()
            .Build()
            .GetConnectionString("Default");
        var settings = new DbConnectionStringBuilder { ConnectionString = connectionString };
        var host = $"{settings["Host"]}";
        var port = settings.TryGetValue("Port", out var value) ? int.Parse($"{value}") : 5432;

        try
        {
            using var client = new TcpClient();
            if (client.ConnectAsync(host, port).Wait(TimeSpan.FromSeconds(2)))
            {
                return;
            }
        }
        catch (AggregateException)
        {
            // Nothing is listening.
        }

        Skip = $"No database at {host}:{port}. Start it with 'docker compose up -d db' and run the Migrations project, or set ConnectionStrings__Default.";
    }
}
