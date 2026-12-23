using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace AutoWorkshop.Infrastructure;

/// <summary>
/// Stops the app from starting on a database without the tables and columns it needs, instead of
/// failing on the first request. Changes nothing. A database that can't be reached doesn't stop
/// it: the readiness health check reports that.
/// </summary>
public sealed class DatabaseSchemaCheck : IHostedLifecycleService
{
    private readonly IServiceProvider _services;

    public DatabaseSchemaCheck(IServiceProvider services)
    {
        _services = services;
    }

    public async Task StartingAsync(CancellationToken cancellationToken)
    {
        using var scope = _services.CreateScope();
        var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AutoWorkshopDbContext>>();
        await using var dbContext = await factory.CreateDbContextAsync(cancellationToken);
        await EnsureUpToDateAsync(dbContext, cancellationToken);
    }

    public static async Task EnsureUpToDateAsync(DbContext dbContext, CancellationToken cancellationToken)
    {
        if (!await CanConnectNowAsync(dbContext, cancellationToken))
        {
            return;
        }

        var sql = dbContext.GetService<ISqlGenerationHelper>();
        foreach (var table in dbContext.Model.GetRelationalModel().Tables)
        {
            await using var command = dbContext.Database.GetDbConnection().CreateCommand();
            command.CommandText = $"SELECT {string.Join(", ", table.Columns.Select(column => sql.DelimitIdentifier(column.Name)))} FROM {sql.DelimitIdentifier(table.Name, table.Schema)} WHERE 1 = 0";
            try
            {
                await command.ExecuteNonQueryAsync(cancellationToken);
            }
            catch (DbException exception)
            {
                throw new InvalidOperationException($"The database is out of date. Run: dotnet run --project src/AutoWorkshop.Migrations ({exception.Message})", exception);
            }
        }
    }

    public Task StartAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StartedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// Whether the database answers now: one try, leaving its connection open. Not
    /// Database.CanConnectAsync, which goes through the connection resilience and retries for about
    /// a minute when nothing is listening; that held up every start (and test) without a database.
    /// </summary>
    public static async Task<bool> CanConnectNowAsync(DbContext dbContext, CancellationToken cancellationToken)
    {
        var connection = dbContext.Database.GetDbConnection();
        if (connection.State == ConnectionState.Open)
        {
            return true;
        }

        try
        {
            await connection.OpenAsync(cancellationToken);
            return true;
        }
        catch (DbException)
        {
            return false;
        }
    }

    public Task StoppingAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task StoppedAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
