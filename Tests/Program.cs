using System.Diagnostics;

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        // Each suite gets its own process, WinForms startup and service container.
        if (args.Length == 0)
        {
            foreach (string key in new[] { "TEST_DB_ID", "TEST_PW", "TEST_NEXT" })
                Environment.SetEnvironmentVariable(key, Guid.NewGuid().ToString());

            foreach (string suite in new[] { "Setup", "PatientUI", "Validation", "Appointments",
                         "Registration", "Reports", "Resize", "Integration", "Reopen", "Localization", "Security" })
            {
                Console.WriteLine(suite);
                using var process = Process.Start(Environment.ProcessPath, suite);
                process.WaitForExit();
                if (process.ExitCode != 0) return 1;
            }
            return 0;
        }

        switch (args[0])
        {
            case "Security": SecurityTests.Run(); break;
            case "Localization": LocalizationTests.Run(); break;
            case "Setup": SetupTests.Run(); break;
            case "PatientUI": PatientUITests.Run(); break;
            case "Validation": ValidationTests.Run(); break;
            case "Appointments": AppointmentsTests.Run(); break;
            case "Registration": RegistrationTests.Run(); break;
            case "Reports": ReportsTests.Run(); break;
            case "Resize": ResizeTests.Run(); break;
            case "Integration":
            case "Reopen":
                Environment.SetEnvironmentVariable("REOPEN", args[0] == "Reopen" ? "yes" : "no");
                IntegrationTests.Run();
                break;
            default: return 1;
        }
        return 0;
    }
}
