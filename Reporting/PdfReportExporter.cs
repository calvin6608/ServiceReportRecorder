using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using ServiceReportRecorder.Models;

namespace ServiceReportRecorder.Reporting;

public static class PdfReportExporter
{
    private const int MinimumItemRows = 4;
    private const double TableHeaderHeight = 26;
    private const double MinimumTableRowHeight = 34;

    public static void Export(ServiceReport report, string path)
    {
        using var document = new PdfDocument();
        document.Info.Title = $"Service Report {report.ReportNumber}";

        var page = AddLandscapePage(document);
        var gfx = XGraphics.FromPdfPage(page);
        var margin = 28d;
        var y = margin;
        var width = page.Width - margin * 2;
        var columns = ScaleColumns(width);

        var titleFont = new XFont("Arial", 26, XFontStyle.Bold);
        var headerFont = new XFont("Arial", 10, XFontStyle.Bold);
        var textFont = new XFont("Arial", 9, XFontStyle.Regular);
        var blue = XColor.FromArgb(31, 78, 121);
        var paleBlue = XColor.FromArgb(217, 234, 247);

        DrawWrapped(gfx, "Service Report", titleFont, new XSolidBrush(blue), Rect(margin, y, columns, 0, 5, 48), false);
        DrawWrapped(gfx, "Sunwell Global\nNo.6-3 Taluen Rd., Tatsun, Changhua 515, Taiwan\nsales@sunwellweb.com.tw | TEL: +886-4-8525161 | www.sunwellglobal.com.tw",
            headerFont, XBrushes.Black, Rect(margin, y, columns, 5, 5, 64), true);
        y += 72;

        DrawInfoGrid(gfx, report, margin, y, columns, headerFont, textFont, paleBlue);
        y += 110;

        var rows = report.Items.Where(HasItemContent).ToList();
        if (rows.Count == 0)
        {
            rows.Add(new ServiceReportItem { ItemNumber = 1 });
        }

        var itemRowCount = Math.Max(MinimumItemRows, rows.Count);
        DrawTableHeader(gfx, margin, y, columns, headerFont, blue);
        y += TableHeaderHeight;

        for (var index = 0; index < itemRowCount; index++)
        {
            var item = index < rows.Count ? rows[index] : new ServiceReportItem { ItemNumber = index + 1 };
            var rowHeight = MeasureTableRowHeight(gfx, columns, index + 1, item, textFont);
            if (y + rowHeight > page.Height - margin)
            {
                gfx.Dispose();
                page = AddLandscapePage(document);
                gfx = XGraphics.FromPdfPage(page);
                y = margin;
                DrawTableHeader(gfx, margin, y, columns, headerFont, blue);
                y += TableHeaderHeight;
            }

            DrawTableRow(gfx, margin, y, columns, index + 1, item, textFont, rowHeight);
            y += rowHeight;
        }

        y += 18;
        if (y > page.Height - 220)
        {
            gfx.Dispose();
            page = AddLandscapePage(document);
            gfx = XGraphics.FromPdfPage(page);
            y = margin;
        }

        DrawSignature(gfx, report, margin, y, columns, headerFont, textFont, paleBlue);

        gfx.Dispose();
        document.Save(path);
    }

    private static PdfPage AddLandscapePage(PdfDocument document)
    {
        var page = document.AddPage();
        page.Size = PdfSharpCore.PageSize.A4;
        page.Orientation = PdfSharpCore.PageOrientation.Landscape;
        return page;
    }

    private static void DrawInfoGrid(XGraphics gfx, ServiceReport report, double x, double y, double[] columns, XFont headerFont, XFont textFont, XColor labelFill)
    {
        const double rowHeight = 24;
        DrawCell(gfx, Rect(x, y, columns, 0, 2, rowHeight), "Report No.", headerFont, labelFill, true);
        DrawCell(gfx, Rect(x, y, columns, 2, 1, rowHeight), report.ReportNumber, textFont, XColors.White, false);
        DrawCell(gfx, Rect(x, y, columns, 3, 1, rowHeight), "Date", headerFont, labelFill, true);
        DrawCell(gfx, Rect(x, y, columns, 4, 4, rowHeight), report.ReportDate.ToString("yyyy-MM-dd"), textFont, XColors.White, false);
        DrawCell(gfx, Rect(x, y, columns, 8, 1, rowHeight * 2), "Done", headerFont, labelFill, true);
        DrawCell(gfx, Rect(x, y, columns, 9, 1, rowHeight), report.IsDone ? "Yes" : string.Empty, textFont, XColors.White, true);
        DrawCell(gfx, Rect(x, y + rowHeight, columns, 9, 1, rowHeight), report.IsDone ? string.Empty : "No", textFont, XColors.White, true);

        y += rowHeight;
        DrawCell(gfx, Rect(x, y, columns, 0, 2, rowHeight), "Company", headerFont, labelFill, true);
        DrawCell(gfx, Rect(x, y, columns, 2, 1, rowHeight), report.Company, textFont, XColors.White, false);
        DrawCell(gfx, Rect(x, y, columns, 3, 1, rowHeight), "Contact", headerFont, labelFill, true);
        DrawCell(gfx, Rect(x, y, columns, 4, 4, rowHeight), report.ContactName, textFont, XColors.White, false);

        y += rowHeight;
        DrawCell(gfx, Rect(x, y, columns, 0, 2, rowHeight), "Machine Serial", headerFont, labelFill, true);
        DrawCell(gfx, Rect(x, y, columns, 2, 1, rowHeight), report.MachineSerial, textFont, XColors.White, false);
        DrawCell(gfx, Rect(x, y, columns, 3, 1, rowHeight), "Model No.", headerFont, labelFill, true);
        DrawCell(gfx, Rect(x, y, columns, 4, 4, rowHeight), report.ModelNumber, textFont, XColors.White, false);

        y += rowHeight;
        DrawCell(gfx, Rect(x, y, columns, 0, 2, rowHeight), "Contract No.", headerFont, labelFill, true);
        DrawCell(gfx, Rect(x, y, columns, 2, 1, rowHeight), report.ContractNumber, textFont, XColors.White, false);
        DrawCell(gfx, Rect(x, y, columns, 3, 1, rowHeight), "Project No.", headerFont, labelFill, true);
        DrawCell(gfx, Rect(x, y, columns, 4, 4, rowHeight), report.ProjectNumber, textFont, XColors.White, false);
    }

    private static void DrawTableHeader(XGraphics gfx, double x, double y, double[] columns, XFont font, XColor fill)
    {
        DrawCell(gfx, Rect(x, y, columns, 0, 1, TableHeaderHeight), "Item", font, fill, true, XBrushes.White);
        DrawCell(gfx, Rect(x, y, columns, 1, 4, TableHeaderHeight), "Description", font, fill, true, XBrushes.White);
        DrawCell(gfx, Rect(x, y, columns, 5, 1, TableHeaderHeight), "Action By", font, fill, true, XBrushes.White);
        DrawCell(gfx, Rect(x, y, columns, 6, 1, TableHeaderHeight), "From", font, fill, true, XBrushes.White);
        DrawCell(gfx, Rect(x, y, columns, 7, 1, TableHeaderHeight), "To", font, fill, true, XBrushes.White);
        DrawCell(gfx, Rect(x, y, columns, 8, 2, TableHeaderHeight), "Status / Solution / Comments", font, fill, true, XBrushes.White);
    }

    private static void DrawTableRow(XGraphics gfx, double x, double y, double[] columns, int rowNumber, ServiceReportItem item, XFont font, double height)
    {
        DrawCell(gfx, Rect(x, y, columns, 0, 1, height), rowNumber.ToString(), font, XColors.White, true);
        DrawCell(gfx, Rect(x, y, columns, 1, 4, height), item.Description, font, XColors.White, false);
        DrawCell(gfx, Rect(x, y, columns, 5, 1, height), item.ActionBy, font, XColors.White, false);
        DrawCell(gfx, Rect(x, y, columns, 6, 1, height), FormatDate(item.AddedDate), font, XColors.White, false);
        DrawCell(gfx, Rect(x, y, columns, 7, 1, height), FormatDate(item.DateCompleted), font, XColors.White, false);
        DrawCell(gfx, Rect(x, y, columns, 8, 2, height), FormatStatusAndComments(item), font, XColors.White, false);
    }

    private static double MeasureTableRowHeight(XGraphics gfx, double[] columns, int rowNumber, ServiceReportItem item, XFont font)
    {
        var values = new[]
        {
            rowNumber.ToString(),
            item.Description,
            item.ActionBy,
            FormatDate(item.AddedDate),
            FormatDate(item.DateCompleted),
            FormatStatusAndComments(item)
        };
        var widths = new[]
        {
            columns[0],
            columns.Skip(1).Take(4).Sum(),
            columns[5],
            columns[6],
            columns[7],
            columns.Skip(8).Take(2).Sum()
        };
        var lineHeight = font.GetHeight() + 1;
        var maxLines = values
            .Select((value, index) => WrapLines(gfx, value, font, Math.Max(1, widths[index] - 8)).Count())
            .DefaultIfEmpty(1)
            .Max();
        return Math.Max(MinimumTableRowHeight, maxLines * lineHeight + 8);
    }

    private static void DrawSignature(XGraphics gfx, ServiceReport report, double x, double y, double[] columns, XFont headerFont, XFont textFont, XColor labelFill)
    {
        const double headerHeight = 24;
        const double signatureHeight = 54;
        const double spacerHeight = 18;
        const double remarkHeight = 104;

        DrawCell(gfx, Rect(x, y, columns, 0, 5, headerHeight), "Seller Representation", headerFont, labelFill, true);
        DrawCell(gfx, Rect(x, y, columns, 5, 5, headerHeight), "Buyer Representation", headerFont, labelFill, true);
        y += headerHeight;

        DrawCell(gfx, Rect(x, y, columns, 0, 5, signatureHeight), report.ServiceEngineer, textFont, XColors.White, false);
        DrawCell(gfx, Rect(x, y, columns, 5, 5, signatureHeight), report.Director, textFont, XColors.White, false);
        y += signatureHeight + spacerHeight;

        DrawCell(gfx, Rect(x, y, columns, 0, 10, headerHeight), "Remark", headerFont, labelFill, true);
        DrawCell(gfx, Rect(x, y + headerHeight, columns, 0, 10, remarkHeight), report.Comment, textFont, XColors.White, false);
    }

    private static double[] ScaleColumns(double pageWidth)
    {
        double[] excelWidths = [5.90625, 10.453125, 25.08984375, 19.81640625, 24.08984375, 13, 14.1796875, 12.7265625, 14.1796875, 22.26953125];
        var scale = pageWidth / excelWidths.Sum();
        return excelWidths.Select(width => width * scale).ToArray();
    }

    private static XRect Rect(double x, double y, double[] columns, int startColumn, int columnSpan, double height)
    {
        var left = x + columns.Take(startColumn).Sum();
        var width = columns.Skip(startColumn).Take(columnSpan).Sum();
        return new XRect(left, y, width, height);
    }

    private static void DrawCell(XGraphics gfx, XRect rect, string value, XFont font, XColor fill, bool centered, XBrush? textBrush = null)
    {
        gfx.DrawRectangle(new XSolidBrush(fill), rect);
        gfx.DrawRectangle(XPens.Black, rect);
        var contentRect = new XRect(rect.X + 4, rect.Y + 4, Math.Max(1, rect.Width - 8), Math.Max(1, rect.Height - 8));
        DrawWrapped(gfx, value, font, textBrush ?? XBrushes.Black, contentRect, centered);
    }

    private static void DrawWrapped(XGraphics gfx, string text, XFont font, XBrush brush, XRect rect, bool alignRight)
    {
        var lines = WrapLines(gfx, text ?? string.Empty, font, rect.Width);
        var lineHeight = font.GetHeight() + 1;
        var y = rect.Y;
        foreach (var line in lines.Take(Math.Max(1, (int)(rect.Height / lineHeight))))
        {
            var x = alignRight ? rect.Right - gfx.MeasureString(line, font).Width : rect.X;
            gfx.DrawString(line, font, brush, x, y + font.GetHeight());
            y += lineHeight;
        }
    }

    private static IEnumerable<string> WrapLines(XGraphics gfx, string text, XFont font, double maxWidth)
    {
        foreach (var paragraph in text.Replace("\r", string.Empty).Split('\n'))
        {
            var words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                yield return string.Empty;
                continue;
            }

            var line = words[0];
            foreach (var word in words.Skip(1))
            {
                var candidate = $"{line} {word}";
                if (gfx.MeasureString(candidate, font).Width <= maxWidth)
                {
                    line = candidate;
                }
                else
                {
                    yield return line;
                    line = word;
                }
            }

            foreach (var wrappedLine in SplitLongLine(gfx, line, font, maxWidth))
            {
                yield return wrappedLine;
            }
        }
    }

    private static IEnumerable<string> SplitLongLine(XGraphics gfx, string line, XFont font, double maxWidth)
    {
        if (gfx.MeasureString(line, font).Width <= maxWidth)
        {
            yield return line;
            yield break;
        }

        var current = string.Empty;
        foreach (var ch in line)
        {
            var candidate = current + ch;
            if (current.Length > 0 && gfx.MeasureString(candidate, font).Width > maxWidth)
            {
                yield return current;
                current = ch.ToString();
            }
            else
            {
                current = candidate;
            }
        }

        if (current.Length > 0)
        {
            yield return current;
        }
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
