using ClosedXML.Excel;
using ServiceReportRecorder.Models;

namespace ServiceReportRecorder.Reporting;

public static class ExcelReportExporter
{
    public static void Export(ServiceReport report, string path)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Service Report");

        sheet.Style.Font.FontName = "Segoe UI";
        sheet.Style.Font.FontSize = 10;
        sheet.PageSetup.PageOrientation = XLPageOrientation.Landscape;
        sheet.PageSetup.PaperSize = XLPaperSize.A4Paper;
        sheet.PageSetup.Margins.Top = 0.35;
        sheet.PageSetup.Margins.Bottom = 0.35;
        sheet.PageSetup.Margins.Left = 0.25;
        sheet.PageSetup.Margins.Right = 0.25;
        sheet.PageSetup.CenterHorizontally = true;
        sheet.PageSetup.PagesWide = 1;
        sheet.PageSetup.PagesTall = 0;

        sheet.Column(1).Width = 10;
        sheet.Column(2).Width = 23;
        sheet.Column(3).Width = 22;
        sheet.Column(4).Width = 16;
        sheet.Column(5).Width = 16;
        sheet.Column(6).Width = 18;
        sheet.Column(7).Width = 18;
        sheet.Column(8).Width = 31;

        sheet.Range("A1:E3").Merge();
        sheet.Cell("A1").Value = "Service Report";
        sheet.Cell("A1").Style.Font.FontSize = 28;
        sheet.Cell("A1").Style.Font.Bold = true;
        sheet.Cell("A1").Style.Font.FontColor = XLColor.FromHtml("#1F4E78");
        sheet.Cell("A1").Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        sheet.Range("F1:H3").Merge();
        sheet.Cell("F1").Value = "Sunwell Global\nNo.6-3 Taluen Rd., Tatsun, Changhua 515, Taiwan\nwww.sunwellglobal.com.tw | TEL: +886-4-8525161 | FAX: +886-4-8534847";
        sheet.Cell("F1").Style.Alignment.WrapText = true;
        sheet.Cell("F1").Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        sheet.Cell("F1").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        sheet.Cell("F1").Style.Font.Bold = true;

        WriteLabel(sheet, "A5", "Report No.");
        WriteValue(sheet, "B5:C5", report.ReportNumber);
        WriteLabel(sheet, "D5", "Date");
        WriteValue(sheet, "E5", report.ReportDate.ToString("yyyy-MM-dd"));
        WriteLabel(sheet, "F5", "Type");
        WriteValue(sheet, "G5:H5", report.Type.ToString());

        WriteLabel(sheet, "A6", "Company");
        WriteValue(sheet, "B6:E6", report.Company);
        WriteLabel(sheet, "F6", "Contact");
        WriteValue(sheet, "G6:H6", report.ContactName);

        WriteLabel(sheet, "A7", "Address");
        WriteValue(sheet, "B7:H7", report.Address);
        WriteLabel(sheet, "A8", "Phone");
        WriteValue(sheet, "B8:C8", report.Phone);
        WriteLabel(sheet, "D8", "Model No.");
        WriteValue(sheet, "E8:H8", report.ModelNumber);

        var tableStart = 10;
        var headers = new[]
        {
            "Item", "Description", "Action By", "Added Date", "Est. Completion", "Completed", "Status", "Solution / Comments"
        };

        for (var column = 1; column <= headers.Length; column++)
        {
            var cell = sheet.Cell(tableStart, column);
            cell.Value = headers[column - 1];
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F4E78");
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Font.Bold = true;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }

        var row = tableStart + 1;
        foreach (var item in report.Items.Where(HasItemContent).DefaultIfEmpty(new ServiceReportItem()))
        {
            sheet.Cell(row, 1).Value = item.ItemNumber == 0 ? row - tableStart : item.ItemNumber;
            sheet.Cell(row, 2).Value = item.Description;
            sheet.Cell(row, 3).Value = item.ActionBy;
            sheet.Cell(row, 4).Value = FormatDate(item.AddedDate);
            sheet.Cell(row, 5).Value = FormatDate(item.EstimatedCompletionDate);
            sheet.Cell(row, 6).Value = FormatDate(item.DateCompleted);
            sheet.Cell(row, 7).Value = item.DateCompleted.HasValue ? "Closed" : "Open";
            sheet.Cell(row, 8).Value = item.SolutionComments;
            row++;
        }

        for (; row <= tableStart + 10; row++)
        {
            sheet.Cell(row, 1).Value = row - tableStart;
        }

        var table = sheet.Range(tableStart, 1, row - 1, 8);
        table.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        table.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        table.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        table.Style.Alignment.WrapText = true;
        sheet.Rows(tableStart + 1, row - 1).Height = 34;

        var summaryRow = row + 1;
        WriteLabel(sheet, summaryRow, 1, "Done");
        WriteValue(sheet, summaryRow, 2, report.IsDone ? "Yes" : "No");
        WriteLabel(sheet, summaryRow, 4, "Note");
        sheet.Range(summaryRow, 5, summaryRow + 1, 8).Merge().Value = report.Note;
        sheet.Range(summaryRow, 5, summaryRow + 1, 8).Style.Alignment.WrapText = true;

        var signatureRow = summaryRow + 4;
        sheet.Range(signatureRow, 1, signatureRow, 2).Merge().Value = "Service Engineer";
        sheet.Range(signatureRow, 3, signatureRow, 4).Merge().Value = "Director";
        sheet.Range(signatureRow, 5, signatureRow, 8).Merge().Value = "Comment";
        sheet.Range(signatureRow, 1, signatureRow, 8).Style.Fill.BackgroundColor = XLColor.FromHtml("#D9EAF7");
        sheet.Range(signatureRow, 1, signatureRow, 8).Style.Font.Bold = true;
        sheet.Range(signatureRow, 1, signatureRow, 8).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        sheet.Range(signatureRow + 1, 1, signatureRow + 3, 2).Merge().Value = report.ServiceEngineer;
        sheet.Range(signatureRow + 1, 3, signatureRow + 3, 4).Merge().Value = report.Director;
        sheet.Range(signatureRow + 1, 5, signatureRow + 3, 8).Merge().Value = report.Comment;
        sheet.Range(summaryRow, 1, signatureRow + 3, 8).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        sheet.Range(summaryRow, 1, signatureRow + 3, 8).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        sheet.Range(signatureRow + 1, 1, signatureRow + 3, 8).Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        sheet.Range(signatureRow + 1, 1, signatureRow + 3, 8).Style.Alignment.WrapText = true;

        sheet.Range("A5:H8").Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        sheet.Range("A5:H8").Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        sheet.SheetView.FreezeRows(tableStart);

        workbook.SaveAs(path);
    }

    private static void WriteLabel(IXLWorksheet sheet, string address, string value)
    {
        var cell = sheet.Cell(address);
        cell.Value = value;
        cell.Style.Font.Bold = true;
        cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#D9EAF7");
    }

    private static void WriteLabel(IXLWorksheet sheet, int row, int column, string value) => WriteLabel(sheet, sheet.Cell(row, column).Address.ToString() ?? string.Empty, value);

    private static void WriteValue(IXLWorksheet sheet, string rangeAddress, string value)
    {
        var range = sheet.Range(rangeAddress);
        range.Merge();
        range.Value = value;
        range.Style.Alignment.WrapText = true;
    }

    private static void WriteValue(IXLWorksheet sheet, int row, int column, string value) => sheet.Cell(row, column).Value = value;

    private static string FormatDate(DateTime? value) => value?.ToString("yyyy-MM-dd") ?? string.Empty;

    private static bool HasItemContent(ServiceReportItem item)
    {
        return !string.IsNullOrWhiteSpace(item.Description)
            || !string.IsNullOrWhiteSpace(item.ActionBy)
            || !string.IsNullOrWhiteSpace(item.SolutionComments)
            || item.EstimatedCompletionDate.HasValue
            || item.DateCompleted.HasValue;
    }
}
