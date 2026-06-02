using PdfSharpCore.Drawing;
using PdfSharpCore.Pdf;
using ServiceReportRecorder.Models;

namespace ServiceReportRecorder.Reporting;

public static class PdfReportExporter
{
    public static void Export(ServiceReport report, string path)
    {
        using var document = new PdfDocument();
        document.Info.Title = $"Service Report {report.ReportNumber}";
        var page = document.AddPage();
        page.Size = PdfSharpCore.PageSize.A4;
        page.Orientation = PdfSharpCore.PageOrientation.Landscape;

        var gfx = XGraphics.FromPdfPage(page);
        var margin = 28d;
        var width = page.Width - margin * 2;
        var y = margin;

        var titleFont = new XFont("Arial", 26, XFontStyle.Bold);
        var headerFont = new XFont("Arial", 10, XFontStyle.Bold);
        var textFont = new XFont("Arial", 9, XFontStyle.Regular);
        var blue = XColor.FromArgb(31, 78, 121);
        var paleBlue = XColor.FromArgb(217, 234, 247);

        gfx.DrawString("Service Report", titleFont, new XSolidBrush(blue), new XRect(margin, y, width / 2, 48), XStringFormats.CenterLeft);
        DrawWrapped(gfx, "Sunwell Global\nNo.6-3 Taluen Rd., Tatsun, Changhua 515, Taiwan\nwww.sunwellglobal.com.tw | TEL: +886-4-8525161 | FAX: +886-4-8534847",
            headerFont, XBrushes.Black, new XRect(margin + width / 2, y, width / 2, 48), true);
        y += 58;

        DrawInfoGrid(gfx, report, margin, y, width, headerFont, textFont, paleBlue);
        y += 92;

        var tableHeaders = new[] { "Item", "Description", "Action By", "Added", "Est. Completion", "Completed", "Status", "Solution / Comments" };
        var columnWidths = new[] { 38d, 170d, 85d, 74d, 90d, 74d, 58d, width - 589d };
        DrawTableHeader(gfx, margin, y, columnWidths, tableHeaders, headerFont, blue);
        y += 28;

        var rows = report.Items.Where(HasItemContent).ToList();
        if (rows.Count == 0)
        {
            rows.Add(new ServiceReportItem { ItemNumber = 1 });
        }

        var rowNumber = 1;
        foreach (var item in rows)
        {
            if (y > page.Height - 165)
            {
                gfx.Dispose();
                page = document.AddPage();
                page.Size = PdfSharpCore.PageSize.A4;
                page.Orientation = PdfSharpCore.PageOrientation.Landscape;
                gfx = XGraphics.FromPdfPage(page);
                y = margin;
                DrawTableHeader(gfx, margin, y, columnWidths, tableHeaders, headerFont, blue);
                y += 28;
            }

            var values = new[]
            {
                (item.ItemNumber == 0 ? rowNumber : item.ItemNumber).ToString(),
                item.Description,
                item.ActionBy,
                FormatDate(item.AddedDate),
                FormatDate(item.EstimatedCompletionDate),
                FormatDate(item.DateCompleted),
                item.DateCompleted.HasValue ? "Closed" : "Open",
                item.SolutionComments
            };
            DrawTableRow(gfx, margin, y, columnWidths, values, textFont);
            y += 38;
            rowNumber++;
        }

        y += 12;
        if (y > page.Height - 150)
        {
            gfx.Dispose();
            page = document.AddPage();
            page.Size = PdfSharpCore.PageSize.A4;
            page.Orientation = PdfSharpCore.PageOrientation.Landscape;
            gfx = XGraphics.FromPdfPage(page);
            y = margin;
        }

        DrawBox(gfx, margin, y, width, 48, XBrushes.White);
        DrawCell(gfx, margin, y, 65, 24, "Done", headerFont, paleBlue, true);
        DrawCell(gfx, margin + 65, y, 70, 24, report.IsDone ? "Yes" : "No", textFont, XColors.White, false);
        DrawCell(gfx, margin + 145, y, 60, 24, "Note", headerFont, paleBlue, true);
        DrawWrapped(gfx, report.Note, textFont, XBrushes.Black, new XRect(margin + 210, y + 5, width - 218, 38), false);
        y += 64;

        DrawCell(gfx, margin, y, width * 0.25, 24, "Service Engineer", headerFont, paleBlue, true);
        DrawCell(gfx, margin + width * 0.25, y, width * 0.25, 24, "Director", headerFont, paleBlue, true);
        DrawCell(gfx, margin + width * 0.5, y, width * 0.5, 24, "Comment", headerFont, paleBlue, true);
        y += 24;
        DrawCell(gfx, margin, y, width * 0.25, 52, report.ServiceEngineer, textFont, XColors.White, false);
        DrawCell(gfx, margin + width * 0.25, y, width * 0.25, 52, report.Director, textFont, XColors.White, false);
        DrawCell(gfx, margin + width * 0.5, y, width * 0.5, 52, report.Comment, textFont, XColors.White, false);

        gfx.Dispose();
        document.Save(path);
    }

    private static void DrawInfoGrid(XGraphics gfx, ServiceReport report, double x, double y, double width, XFont headerFont, XFont textFont, XColor labelFill)
    {
        DrawCell(gfx, x, y, 80, 24, "Report No.", headerFont, labelFill, true);
        DrawCell(gfx, x + 80, y, 170, 24, report.ReportNumber, textFont, XColors.White, false);
        DrawCell(gfx, x + 250, y, 60, 24, "Date", headerFont, labelFill, true);
        DrawCell(gfx, x + 310, y, 105, 24, report.ReportDate.ToString("yyyy-MM-dd"), textFont, XColors.White, false);
        DrawCell(gfx, x + 415, y, 55, 24, "Type", headerFont, labelFill, true);
        DrawCell(gfx, x + 470, y, width - 470, 24, report.Type.ToString(), textFont, XColors.White, false);

        y += 24;
        DrawCell(gfx, x, y, 80, 24, "Company", headerFont, labelFill, true);
        DrawCell(gfx, x + 80, y, 335, 24, report.Company, textFont, XColors.White, false);
        DrawCell(gfx, x + 415, y, 55, 24, "Contact", headerFont, labelFill, true);
        DrawCell(gfx, x + 470, y, width - 470, 24, report.ContactName, textFont, XColors.White, false);

        y += 24;
        DrawCell(gfx, x, y, 80, 24, "Address", headerFont, labelFill, true);
        DrawCell(gfx, x + 80, y, width - 80, 24, report.Address, textFont, XColors.White, false);

        y += 24;
        DrawCell(gfx, x, y, 80, 24, "Phone", headerFont, labelFill, true);
        DrawCell(gfx, x + 80, y, 170, 24, report.Phone, textFont, XColors.White, false);
        DrawCell(gfx, x + 250, y, 80, 24, "Model No.", headerFont, labelFill, true);
        DrawCell(gfx, x + 330, y, width - 330, 24, report.ModelNumber, textFont, XColors.White, false);
    }

    private static void DrawTableHeader(XGraphics gfx, double x, double y, double[] widths, string[] headers, XFont font, XColor fill)
    {
        var currentX = x;
        for (var i = 0; i < headers.Length; i++)
        {
            DrawCell(gfx, currentX, y, widths[i], 28, headers[i], font, fill, true, XBrushes.White);
            currentX += widths[i];
        }
    }

    private static void DrawTableRow(XGraphics gfx, double x, double y, double[] widths, string[] values, XFont font)
    {
        var currentX = x;
        for (var i = 0; i < values.Length; i++)
        {
            DrawCell(gfx, currentX, y, widths[i], 38, values[i], font, XColors.White, false);
            currentX += widths[i];
        }
    }

    private static void DrawCell(XGraphics gfx, double x, double y, double width, double height, string value, XFont font, XColor fill, bool centered, XBrush? textBrush = null)
    {
        DrawBox(gfx, x, y, width, height, new XSolidBrush(fill));
        DrawWrapped(gfx, value, font, textBrush ?? XBrushes.Black, new XRect(x + 4, y + 4, width - 8, height - 8), centered);
    }

    private static void DrawBox(XGraphics gfx, double x, double y, double width, double height, XBrush fill)
    {
        gfx.DrawRectangle(fill, x, y, width, height);
        gfx.DrawRectangle(XPens.Black, x, y, width, height);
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

            yield return line;
        }
    }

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
