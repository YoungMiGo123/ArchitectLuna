using ArchitectLuna.EndToEnd.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.EndToEnd.Tests;

/// <summary>
/// Plan 012: every sample (one convention — solution.yaml + features/&lt;module&gt;/&lt;feature&gt;.yaml,
/// slnx) is applied from its own folder through the real CLI and the generated solution builds;
/// a second apply of the unchanged spec changes nothing. Together with billing and catalog
/// (SpecApplyTests) the samples cover both adapters, every persistence provider, both
/// architectures and both API styles. events also has a module named like its solution
/// (Ticketing/Ticketing), which needs fully qualified generated type names.
/// </summary>
public sealed class ModularSampleTests
{
    [Theory]
    [Trait("Category", "EndToEnd")]
    [InlineData("commerce", "Commerce", "src/Commerce.Api/Features/Billing/Invoices/InvoicesController.cs", "src/Commerce.Infrastructure/Configurations/InvoiceConfiguration.cs")]
    [InlineData("clinic", "Clinic", "src/Clinic.Api/Features/Scheduling/Appointments/CreateAppointment/CreateAppointmentEndpoint.cs", "src/Clinic.Api/Persistence/Entities/Patient.cs")]
    [InlineData("logistics", "Logistics", "src/Logistics.Api/Features/Dispatch/DeliveryRuns/StartRun/StartRunEndpoint.cs", "src/Logistics.Domain/Documents/Warehouse.cs")]
    [InlineData("hr", "PeopleHub", "src/PeopleHub.Api/Features/People/Employees/EmployeesController.cs", "src/PeopleHub.Infrastructure/Configurations/PayslipConfiguration.cs")]
    [InlineData("events", "Ticketing", "src/Ticketing.Api/Features/Ticketing/Bookings/BookingsController.cs", "src/Ticketing.Api/Persistence/Configurations/SeatConfiguration.cs")]
    [InlineData("helpdesk", "Helpdesk", "src/Helpdesk.Api/Features/Support/SupportTickets/AssignTicket/AssignTicketEndpoint.cs", "src/Helpdesk.Api/Persistence/Entities/Article.cs")]
    public void ModularSample_AppliesFromItsFolder_AndBuilds(string sample, string solution, string expectedFile, string expectedModuleFile)
    {
        var cli = CliLocator.ResolveCliDllPath();
        var specPath = Path.Combine(CliLocator.LocateRepoRoot(AppContext.BaseDirectory), "samples", sample, "solution.yaml");
        var workDir = TempWorkspace.CreateUnique();
        try
        {
            var apply = ProcessRunner.RunCli(cli, workDir, "apply", specPath, "--output", workDir, "--no-format");
            Assert.True(apply.ExitCode == 0, $"apply failed:\n{apply}");

            var root = Path.Combine(workDir, solution);
            Assert.True(File.Exists(Path.Combine(root, $"{solution}.slnx")), "every sample uses slnx");
            Assert.True(File.Exists(Path.Combine(root, expectedFile)), $"missing {expectedFile}");
            Assert.True(File.Exists(Path.Combine(root, expectedModuleFile)), $"missing {expectedModuleFile}");
            Assert.True(Directory.GetFiles(Path.Combine(root, ".architect", "features"), "*.yaml", SearchOption.AllDirectories).Length >= 3);

            var build = ProcessRunner.RunDotnetBuild(root);
            Assert.True(build.ExitCode == 0, $"build failed:\n{build}");

            var again = ProcessRunner.RunCli(cli, workDir, "apply", specPath, "--output", workDir, "--no-format");
            Assert.True(again.ExitCode == 0, $"second apply failed:\n{again}");
            Assert.Contains("already matches", again.CombinedOutputNormalized());
        }
        finally
        {
            TempWorkspace.TryDelete(workDir);
        }
    }
}
