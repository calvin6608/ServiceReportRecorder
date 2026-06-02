using ServiceReportRecorder.Data;

namespace ServiceReportRecorder;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var databasePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SunwellGlobal",
            "ServiceReports",
            "service-reports.db");

        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
        var repository = new ServiceReportRepository(databasePath);
        repository.Initialize();

        Application.Run(new MainForm(repository));
    }
}
