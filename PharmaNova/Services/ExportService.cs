using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PharmaNova.Services
{
    public class ExportTable
    {
        public string Title { get; set; } = string.Empty;
        public string ShopName { get; set; } = string.Empty;
        public string GeneratedBy { get; set; } = string.Empty;
        public string GeneratedAt { get; set; } = string.Empty;
        public string? Filter { get; set; }
        public List<string> Headers { get; set; } = new();
        public List<string[]> Rows { get; set; } = new();
    }

    public interface IExportService
    {
        byte[] ToExcel(ExportTable table);
        byte[] ToPdf(ExportTable table);
    }

    public class ExportService : IExportService
    {
        private const string Teal = "#0f4c5c";

        public byte[] ToExcel(ExportTable table)
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add(SheetName(table.Title));
            var columnCount = table.Headers.Count;
            const int headerRow = 5;

            sheet.Cell(1, 1).Value = table.ShopName;
            sheet.Cell(1, 1).Style.Font.Bold = true;
            sheet.Cell(1, 1).Style.Font.FontSize = 14;

            sheet.Cell(2, 1).Value = table.Title;
            sheet.Cell(2, 1).Style.Font.Bold = true;
            sheet.Cell(2, 1).Style.Font.FontSize = 12;

            sheet.Cell(3, 1).Value = MetaLine(table);
            sheet.Cell(3, 1).Style.Font.FontColor = XLColor.Gray;

            for (var c = 0; c < columnCount; c++)
                sheet.Cell(headerRow, c + 1).Value = table.Headers[c];

            var headerRange = sheet.Range(headerRow, 1, headerRow, columnCount);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Font.FontColor = XLColor.White;
            headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml(Teal);

            var rowIndex = headerRow;
            foreach (var row in table.Rows)
            {
                rowIndex++;
                for (var c = 0; c < columnCount && c < row.Length; c++)
                    sheet.Cell(rowIndex, c + 1).Value = row[c];
            }

            var tableRange = sheet.Range(headerRow, 1, rowIndex, columnCount);
            tableRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            tableRange.Style.Border.InsideBorderColor = XLColor.FromHtml("#e5e7eb");
            tableRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            tableRange.Style.Border.OutsideBorderColor = XLColor.FromHtml("#d1d5db");

            for (var c = 1; c <= columnCount; c++)
            {
                var column = sheet.Column(c);
                column.AdjustToContents(headerRow, rowIndex);
                if (column.Width < 10) column.Width = 10;
                if (column.Width > 60) column.Width = 60;
            }

            sheet.SheetView.FreezeRows(headerRow);

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        public byte[] ToPdf(ExportTable table)
        {
            var landscape = table.Headers.Count > 5;
            var meta = MetaLine(table);

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(landscape ? PageSizes.A4.Landscape() : PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(9));

                    page.Header().PaddingBottom(10).Column(column =>
                    {
                        column.Item().Text(table.ShopName).FontSize(16).Bold().FontColor(Teal);
                        column.Item().Text(table.Title).FontSize(12).SemiBold();
                        column.Item().Text(meta).FontSize(8).FontColor(Colors.Grey.Darken1);
                    });

                    page.Content().Element(content =>
                    {
                        if (table.Rows.Count == 0)
                        {
                            content.PaddingVertical(20).AlignCenter().Text("No records found").FontColor(Colors.Grey.Darken1);
                            return;
                        }

                        content.Table(grid =>
                        {
                            grid.ColumnsDefinition(columns =>
                            {
                                for (var c = 0; c < table.Headers.Count; c++)
                                {
                                    if (c == 0 && table.Headers[0] == "#")
                                        columns.ConstantColumn(35);
                                    else
                                        columns.RelativeColumn();
                                }
                            });

                            grid.Header(header =>
                            {
                                foreach (var title in table.Headers)
                                {
                                    header.Cell()
                                        .Background(Teal)
                                        .Padding(5)
                                        .Text(title)
                                        .FontColor(Colors.White)
                                        .SemiBold();
                                }
                            });

                            for (var r = 0; r < table.Rows.Count; r++)
                            {
                                var row = table.Rows[r];
                                var fill = r % 2 == 0 ? "#ffffff" : "#f4f9fa";

                                for (var c = 0; c < table.Headers.Count; c++)
                                {
                                    var text = c < row.Length ? row[c] : string.Empty;
                                    grid.Cell()
                                        .Background(fill)
                                        .BorderBottom(1)
                                        .BorderColor("#e5e7eb")
                                        .Padding(5)
                                        .Text(text);
                                }
                            }
                        });
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.DefaultTextStyle(x => x.FontSize(8).FontColor(Colors.Grey.Darken1));
                        text.Span("Page ");
                        text.CurrentPageNumber();
                        text.Span(" of ");
                        text.TotalPages();
                    });
                });
            });

            return document.GeneratePdf();
        }

        private static string MetaLine(ExportTable table)
        {
            var line = $"Generated {table.GeneratedAt}";
            if (!string.IsNullOrWhiteSpace(table.GeneratedBy))
                line += $" by {table.GeneratedBy}";
            if (!string.IsNullOrWhiteSpace(table.Filter))
                line += $"  |  Filter: {table.Filter}";
            line += $"  |  {table.Rows.Count} records";
            return line;
        }

        private static string SheetName(string title)
        {
            var invalid = new[] { ':', '\\', '/', '?', '*', '[', ']' };
            var name = new string(title.Where(ch => !invalid.Contains(ch)).ToArray()).Trim();
            if (name.Length == 0) name = "Sheet1";
            return name.Length > 31 ? name.Substring(0, 31) : name;
        }
    }
}