using ServiceReportRecorder.Data;

namespace ServiceReportRecorder;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var databasePath = Path.Combine(AppContext.BaseDirectory, "service-reports.db");
        var repository = new ServiceReportRepository(databasePath);
        repository.Initialize();

        Application.Run(new MainForm(repository));
    }
}
