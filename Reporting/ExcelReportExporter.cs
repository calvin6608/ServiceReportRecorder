using ClosedXML.Excel;
using ServiceReportRecorder.Models;

namespace ServiceReportRecorder.Reporting;

public static class ExcelReportExporter
{
    private const int FirstItemRow = 11;
    private const int MinimumItemRows = 4;

    public static void Export(ServiceReport report, string path)
    {
        using var workbook = CreateWorkbook();
        var sheet = workbook.Worksheets.FirstOrDefault() ?? workbook.Worksheets.Add("Service Report");
        var items = report.Items.Where(HasItemContent).ToList();
        if (items.Count == 0)
        {
            items.Add(new ServiceReportItem { ItemNumber = 1 });
        }

        var itemRowCount = Math.Max(MinimumItemRows, items.Count);
        PrepareSheet(sheet, itemRowCount);
        PopulateReport(sheet, report, items, itemRowCount);

        workbook.SaveAs(path);
    }

    private static XLWorkbook CreateWorkbook()
    {
        foreach (var templatePath in GetTemplatePaths())
        {
            if (File.Exists(templatePath))
            {
                return new XLWorkbook(templatePath);
            }
        }

        return new XLWorkbook();
    }

    private static IEnumerable<string> GetTemplatePaths()
    {
        yield return Path.Combine(AppContext.BaseDirectory, "ServiceReport.xlsx");
        yield return Path.Combine(Environment.CurrentDirectory, "ServiceReport.xlsx");
    }

    private static void PrepareSheet(IXLWorksheet sheet, int itemRowCount)
    {
        foreach (var range in sheet.MergedRanges.ToList())
        {
            range.Unmerge();
        }

        sheet.Name = "Service Report";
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

        double[] widths = [5.9, 10.45, 25.1, 19.8, 24.1, 13, 14.2, 12.7, 14.2, 22.3];
        for (var column = 1; column <= widths.Length; column++)
        {
            sheet.Column(column).Width = widths[column - 1];
        }

        var itemEndRow = FirstItemRow + itemRowCount - 1;
        var remarkHeaderRow = itemEndRow + 2;
        var remarkValueRow = remarkHeaderRow + 1;
        var remarkEndRow = remarkHeaderRow + 5;
        var sellerHeaderRow = remarkHeaderRow + 7;
        var sellerValueRow = sellerHeaderRow + 1;
        var lastRow = sellerHeaderRow + 2;
        sheet.Range(1, 1, lastRow, 10).Clear(XLClearOptions.Contents);
        sheet.Range(1, 1, lastRow, 10).Style.Fill.BackgroundColor = XLColor.White;
        sheet.Range(1, 1, lastRow, 10).Style.Border.OutsideBorder = XLBorderStyleValues.None;
        sheet.Range(1, 1, lastRow, 10).Style.Border.InsideBorder = XLBorderStyleValues.None;

        sheet.Rows(1, lastRow).Height = 16;
        sheet.Row(10).Height = 19;
        for (var row = FirstItemRow; row < FirstItemRow + itemRowCount; row++)
        {
            sheet.Row(row).Height = 34;
        }
        sheet.Row(remarkHeaderRow).Height = 20;
        sheet.Rows(remarkValueRow, remarkEndRow).Height = 28;
        sheet.Row(sellerHeaderRow).Height = 20;
        sheet.Rows(sellerValueRow, lastRow).Height = 24;

        Merge(sheet, "A1:E3");
        Merge(sheet, "F1:J4");
        Merge(sheet, "A5:B5");
        Merge(sheet, "A6:B6");
        Merge(sheet, "A7:B7");
        Merge(sheet, "A8:B8");
        Merge(sheet, "I5:I6");
        Merge(sheet, "B10:E10");
        Merge(sheet, "I10:J10");
        for (var row = FirstItemRow; row < FirstItemRow + itemRowCount; row++)
        {
            Merge(sheet, row, 2, row, 5);
            Merge(sheet, row, 9, row, 10);
        }

        Merge(sheet, remarkHeaderRow, 1, remarkHeaderRow, 10);
        Merge(sheet, remarkValueRow, 1, remarkEndRow, 10);
        Merge(sheet, sellerHeaderRow, 1, sellerHeaderRow, 5);
        Merge(sheet, sellerHeaderRow, 6, sellerHeaderRow, 10);
        Merge(sheet, sellerValueRow, 1, lastRow, 5);
        Merge(sheet, sellerValueRow, 6, lastRow, 10);

        WriteStaticTemplateText(sheet, remarkHeaderRow, sellerHeaderRow);
        ApplyTemplateStyles(sheet, itemRowCount, remarkHeaderRow, sellerHeaderRow, lastRow);
    }

    private static void WriteStaticTemplateText(IXLWorksheet sheet, int remarkHeaderRow, int sellerHeaderRow)
    {
        sheet.Cell("A1").Value = "Service Report";
        sheet.Cell("F1").Value = "Sunwell Global\nNo.6-3 Taluen Rd., Tatsun, Changhua 515, Taiwan\nsales@sunwellweb.com.tw | TEL: +886-4-8525161 | www.sunwellglobal.com.tw";

        sheet.Cell("A5").Value = "Report No.";
        sheet.Cell("D5").Value = "Date";
        sheet.Cell("I5").Value = "Done";
        sheet.Cell("A6").Value = "Company";
        sheet.Cell("D6").Value = "Contact";
        sheet.Cell("A7").Value = "Machine Serial";
        sheet.Cell("D7").Value = "Model No.";
        sheet.Cell("A8").Value = "Contract No.";
        sheet.Cell("D8").Value = "Project No.";

        sheet.Cell("A10").Value = "Item";
        sheet.Cell("B10").Value = "Description";
        sheet.Cell("F10").Value = "Action By";
        sheet.Cell("G10").Value = "From";
        sheet.Cell("H10").Value = "To";
        sheet.Cell("I10").Value = "Status / Solution / Comments";

        sheet.Cell(remarkHeaderRow, 1).Value = "Remark";
        sheet.Cell(sellerHeaderRow, 1).Value = "Seller Representation";
        sheet.Cell(sellerHeaderRow, 6).Value = "Buyer Representation";
    }

    private static void ApplyTemplateStyles(IXLWorksheet sheet, int itemRowCount, int remarkHeaderRow, int sellerHeaderRow, int lastRow)
    {
        var blue = XLColor.FromHtml("#1F4E78");
        var paleBlue = XLColor.FromHtml("#D9EAF7");

        sheet.Cell("A1").Style.Font.FontSize = 28;
        sheet.Cell("A1").Style.Font.Bold = true;
        sheet.Cell("A1").Style.Font.FontColor = blue;
        sheet.Cell("A1").Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        sheet.Cell("F1").Style.Alignment.WrapText = true;
        sheet.Cell("F1").Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        sheet.Cell("F1").Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        sheet.Cell("F1").Style.Font.Bold = true;

        var infoRange = sheet.Range("A5:J8");
        infoRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        infoRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        infoRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        foreach (var address in new[] { "A5:B5", "D5", "I5:I6", "A6:B6", "D6", "A7:B7", "D7", "A8:B8", "D8" })
        {
            sheet.Range(address).Style.Fill.BackgroundColor = paleBlue;
            sheet.Range(address).Style.Font.Bold = true;
        }

        var tableRange = sheet.Range(10, 1, FirstItemRow + itemRowCount - 1, 10);
        tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        tableRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        tableRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;
        tableRange.Style.Alignment.WrapText = true;

        var headerRange = sheet.Range("A10:J10");
        headerRange.Style.Fill.BackgroundColor = blue;
        headerRange.Style.Font.FontColor = XLColor.White;
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        var signatureRange = sheet.Range(remarkHeaderRow, 1, lastRow, 10);
        signatureRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        signatureRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        signatureRange.Style.Alignment.WrapText = true;
        signatureRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Top;

        foreach (var header in new[] { sheet.Range(remarkHeaderRow, 1, remarkHeaderRow, 10), sheet.Range(sellerHeaderRow, 1, sellerHeaderRow, 5), sheet.Range(sellerHeaderRow, 6, sellerHeaderRow, 10) })
        {
            header.Style.Fill.BackgroundColor = paleBlue;
            header.Style.Font.Bold = true;
            header.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            header.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }
    }

    private static void PopulateReport(IXLWorksheet sheet, ServiceReport report, List<ServiceReportItem> items, int itemRowCount)
    {
        sheet.Cell("C5").Value = report.ReportNumber;
        sheet.Cell("E5").Value = report.ReportDate.ToString("yyyy-MM-dd");
        sheet.Cell("J5").Value = report.IsDone ? "Yes" : string.Empty;
        sheet.Cell("J6").Value = report.IsDone ? string.Empty : "No";
        sheet.Cell("C6").Value = report.Company;
        sheet.Cell("E6").Value = report.ContactName;
        sheet.Cell("C7").Value = report.MachineSerial;
        sheet.Cell("E7").Value = report.ModelNumber;
        sheet.Cell("C8").Value = report.ContractNumber;
        sheet.Cell("E8").Value = report.ProjectNumber;

        for (var index = 0; index < itemRowCount; index++)
        {
            var row = FirstItemRow + index;
            sheet.Cell(row, 1).Value = index + 1;
            if (index >= items.Count)
            {
                continue;
            }

            var item = items[index];
            sheet.Cell(row, 2).Value = item.Description;
            sheet.Cell(row, 6).Value = item.ActionBy;
            sheet.Cell(row, 7).Value = FormatDate(item.AddedDate);
            sheet.Cell(row, 8).Value = FormatDate(item.DateCompleted);
            sheet.Cell(row, 9).Value = FormatStatusAndComments(item);
        }

        var itemEndRow = FirstItemRow + itemRowCount - 1;
        var remarkHeaderRow = itemEndRow + 2;
        var sellerHeaderRow = remarkHeaderRow + 7;
        sheet.Cell(sellerHeaderRow + 1, 1).Value = report.ServiceEngineer;
        sheet.Cell(sellerHeaderRow + 1, 6).Value = report.Director;
        sheet.Cell(remarkHeaderRow + 1, 1).Value = report.Comment;
    }

    private static void Merge(IXLWorksheet sheet, string address) => sheet.Range(address).Merge();

    private static void Merge(IXLWorksheet sheet, int firstRow, int firstColumn, int lastRow, int lastColumn)
    {
        sheet.Range(firstRow, firstColumn, lastRow, lastColumn).Merge();
    }

    private static string FormatDate(DateTime? value) => value?.ToString("yyyy-MM-dd") ?? string.Empty;

    private static string FormatStatusAndComments(ServiceReportItem item)
    {
        var status = item.DateCompleted.HasValue ? "Closed" : "Open";
        return string.IsNullOrWhiteSpace(item.SolutionComments) ? status : $"{status}\n{item.SolutionComments.Trim()}";
    }

    private static bool HasItemContent(ServiceReportItem item)
    {
        return !string.IsNullOrWhiteSpace(item.Description)
            || !string.IsNullOrWhiteSpace(item.ActionBy)
            || !string.IsNullOrWhiteSpace(item.SolutionComments)
            || item.DateCompleted.HasValue;
    }
}
