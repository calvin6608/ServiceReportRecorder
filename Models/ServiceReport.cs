namespace ServiceReportRecorder.Models;

public sealed class ServiceReport
{
    public long Id { get; set; }
    public string ReportNumber { get; set; } = string.Empty;
    public DateTime ReportDate { get; set; } = DateTime.Today;
    public string Company { get; set; } = string.Empty;
    public string ContactName { get; set; } = string.Empty;
    public string MachineSerial { get; set; } = string.Empty;
    public string ModelNumber { get; set; } = string.Empty;
    public string ContractNumber { get; set; } = string.Empty;
    public string ProjectNumber { get; set; } = string.Empty;
    public bool IsDone { get; set; }
    public string ServiceEngineer { get; set; } = string.Empty;
    public string Director { get; set; } = string.Empty;
    public string Comment { get; set; } = string.Empty;
    public List<ServiceReportItem> Items { get; set; } = [];
}
