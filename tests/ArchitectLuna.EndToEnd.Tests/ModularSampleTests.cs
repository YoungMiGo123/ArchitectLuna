using ArchitectLuna.EndToEnd.Tests.Infrastructure;
using Xunit;

namespace ArchitectLuna.EndToEnd.Tests;

/// <summary>
/// Plan 008: every sample (one convention — solution.yaml + modules/&lt;module&gt;/&lt;feature&gt;.yaml,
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
    [InlineData("commerce", "Commerce", "src/Commerce.Api/Modules/Billing/Controllers/Invoices/InvoicesController.cs", "src/Commerce.Infrastructure/Modules/Billing/Configurations/InvoiceConfiguration.cs")]
    [InlineData("clinic", "Clinic", "src/Clinic.Api/Modules/Scheduling/Features/Appointments/CreateAppointment/CreateAppointmentEndpoint.cs", "src/Clinic.Api/Persistence/Modules/Patients/Entities/Patient.cs")]
    [InlineData("logistics", "Logistics", "src/Logistics.Api/Modules/Dispatch/Features/DeliveryRuns/StartRun/StartRunEndpoint.cs", "src/Logistics.Domain/Modules/Warehousing/Documents/Warehouse.cs")]
    [InlineData("hr", "PeopleHub", "src/PeopleHub.Api/Modules/People/Controllers/Employees/EmployeesController.cs", "src/PeopleHub.Infrastructure/Modules/Payroll/Configurations/PayslipConfiguration.cs")]
    [InlineData("events", "Ticketing", "src/Ticketing.Api/Modules/Ticketing/Controllers/Bookings/BookingsController.cs", "src/Ticketing.Api/Persistence/Modules/Venues/Configurations/SeatConfiguration.cs")]
    [InlineData("helpdesk", "Helpdesk", "src/Helpdesk.Api/Modules/Support/Features/SupportTickets/AssignTicket/AssignTicketEndpoint.cs", "src/Helpdesk.Api/Persistence/Modules/Knowledge/Entities/Article.cs")]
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
