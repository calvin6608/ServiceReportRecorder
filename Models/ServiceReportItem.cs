namespace ServiceReportRecorder.Models;

public sealed class ServiceReportItem
{
    public long Id { get; set; }
    public long ReportId { get; set; }
    public int ItemNumber { get; set; }
    public string Description { get; set; } = string.Empty;
    public string ActionBy { get; set; } = string.Empty;
    public DateTime? AddedDate { get; set; } = DateTime.Today;
    public DateTime? EstimatedCompletionDate { get; set; }
    public DateTime? DateCompleted { get; set; }
    public string SolutionComments { get; set; } = string.Empty;
}
