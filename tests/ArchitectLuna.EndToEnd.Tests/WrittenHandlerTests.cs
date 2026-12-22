using ArchitectLuna.EndToEnd.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.EndToEnd.Tests;

/// <summary>
/// Plan 014: a solution with links, read-only fields, declared query results and a command without a
/// body. Its bespoke handlers are written only inside their region; they compile, and another apply
/// leaves them as they are.
/// </summary>
public sealed class WrittenHandlerTests
{
    private const string Spec = """
        solution: Clinic
        adapter: ADAPTER
        persistence: PERSISTENCE
        architecture: ARCHITECTURE
        apiStyle: STYLE
        database: { applyMode: on-startup }
        features:
          - name: Customers
            entities:
              - name: Customer
                behaviours: [audit, softDelete]
                fields: [Name: string]
          - name: Appointments
            entities:
              - name: Appointment
                fields:
                  - { name: CustomerId, type: Guid, references: Customer }
                  - StartTime: DateTimeOffset
                  - { name: CancelledAt, type: "DateTimeOffset?", readOnly: true }
            commands:
              - { name: CancelAppointment, kind: update, route: "/api/appointments/{id}/cancel" }
              - name: RescheduleAppointment
                kind: update
                fields: [StartTime: DateTimeOffset]
            queries:
              - name: GetAppointmentsByCustomer
                params: [CustomerId: Guid]
                returns: Appointment
                paged: true
        """;

    private const string Paged = """
        var items = appointments.Select(a => new GetAppointmentsByCustomerResult(a.Id, a.CustomerId, a.StartTime, a.CancelledAt)).ToList();
        return Result<PagedResult<GetAppointmentsByCustomerResult>>.Success(new PagedResult<GetAppointmentsByCustomerResult>(items, message.Page, message.PageSize, total));
        """;

    [Theory]
    [Trait("Category", "EndToEnd")]
    [InlineData("wolverine", "marten", "clean-architecture", "controllers")]
    [InlineData("mediator", "efcore-postgres", "vertical-slice", "minimal-api")]
    public void HandlersWrittenInTheirRegion_Compile_AndSurviveAnotherApply(string adapter, string persistence, string architecture, string style)
    {
        var marten = persistence == "marten";
        string Change(string operation, string change) => $$"""
            var appointment = await {{(marten ? "session.LoadAsync<Appointment>(message.Id, cancellationToken)" : "dbContext.Appointments.FindAsync(new object[] { message.Id }, cancellationToken)")}};
            if (appointment is null)
            {
                return Result<{{operation}}Result>.Failure(Error.NotFound($"Appointment '{message.Id}' was not found."));
            }

            {{change}}
            {{(marten ? "session.Store(appointment);\nawait session" : "await dbContext")}}.SaveChangesAsync(cancellationToken);
            return Result<{{operation}}Result>.Success(new {{operation}}Result(appointment.Id));
            """;

        var source = marten ? "session.Query<Appointment>()" : "dbContext.Appointments";
        var bodies = new Dictionary<string, string>
        {
            ["CancelAppointment"] = Change("CancelAppointment", "appointment.CancelledAt = DateTimeOffset.UtcNow;"),
            ["RescheduleAppointment"] = Change("RescheduleAppointment", "appointment.StartTime = message.StartTime;"),
            ["GetAppointmentsByCustomer"] = $"""
                var mine = {source}.Where(a => a.CustomerId == message.CustomerId);
                long total = await mine.CountAsync(cancellationToken);
                var appointments = await mine.OrderBy(a => a.StartTime).Skip((message.Page - 1) * message.PageSize).Take(message.PageSize).ToListAsync(cancellationToken);
                {Paged}
                """,
        };

        var cli = CliLocator.ResolveCliDllPath();
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            var spec = Path.Combine(workDir, "spec.yaml");
            File.WriteAllText(spec, Spec.Replace("ADAPTER", adapter).Replace("PERSISTENCE", persistence).Replace("ARCHITECTURE", architecture).Replace("STYLE", style));
            var apply = ProcessRunner.RunCli(cli, workDir, "apply", spec);
            Assert.True(apply.ExitCode == 0, $"apply failed:\n{apply}");

            var root = Path.Combine(workDir, "Clinic");
            var written = new Dictionary<string, string>();
            foreach (var (operation, body) in bodies)
            {
                var path = Directory.GetFiles(Path.Combine(root, "src"), $"{operation}Handler.cs", SearchOption.AllDirectories).Single();
                var stub = File.ReadAllText(path);
                Assert.Contains("throw new NotImplementedException();", stub);
                File.WriteAllText(path, stub.Replace("throw new NotImplementedException();", body));
                written[path] = Region(File.ReadAllText(path));
            }

            for (var i = 0; i < 2; i++)
            {
                var again = ProcessRunner.RunCli(cli, workDir, "apply", spec, "--no-format");
                Assert.True(again.ExitCode == 0, $"apply failed:\n{again}");
                Assert.DoesNotContain("To write by hand", again.CombinedOutputNormalized());
                Assert.All(written, w => Assert.Equal(w.Value, Region(File.ReadAllText(w.Key))));
            }

            var build = ProcessRunner.RunDotnetBuild(root);
            Assert.True(build.ExitCode == 0, $"build failed:\n{build}");
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }

    private static string Region(string content)
    {
        const string open = "<architect:region name=\"handler-body\">";
        var start = content.IndexOf(open, StringComparison.Ordinal) + open.Length;
        return content[start..content.IndexOf("// </architect:region>", start, StringComparison.Ordinal)];
    }
}
