using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using S = DocumentFormat.OpenXml.Spreadsheet;

namespace AirlineManagement.Reports.Builders;

public sealed class ExcelBuilder
{
    private readonly List<S.Row> _rows = [];
    private readonly List<double> _widths = [];
    private readonly List<int> _fullWidthRows = [];

    public void AddTitle(string text) => AddHeading(text, true);

    public void AddText(string text) => AddHeading(text, false);

    public void AddTable(string[] headers, double[] widths, IEnumerable<object?[]> rows, object?[] totals)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(widths);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(totals);
        if (headers.Length is 0 or > 16384 || widths.Length != headers.Length || totals.Length != headers.Length ||
            widths.Any(w => !double.IsFinite(w) || w <= 0 || w > 255))
            throw new ArgumentException("Проверьте число колонок, итогов и ширину каждой колонки (до 255). ");

        var pending = new List<S.Row>();
        void AppendRow(object?[] values, bool bold, bool header)
        {
            if (values is null || values.Length != headers.Length)
                throw new ArgumentException("Число значений не совпадает с числом колонок.");
            int index = checked(_rows.Count + pending.Count + 1);
            ValidateRowIndex(index);
            pending.Add(new S.Row(values.Select((v, col) => Cell(v, col, index, bold, header))) { RowIndex = (uint)index });
        }
        AppendRow(headers, true, true);
        foreach (var row in rows)
            AppendRow(row, false, false);
        AppendRow(totals, true, false);
        _rows.AddRange(pending);
        for (int i = 0; i < widths.Length; i++)
        {
            if (i == _widths.Count) _widths.Add(widths[i]);
            else _widths[i] = Math.Max(_widths[i], widths[i]);
        }
    }

    public void Save(string path)
    {
        using var doc = SpreadsheetDocument.Create(path, SpreadsheetDocumentType.Workbook);
        var book = doc.AddWorkbookPart();
        book.Workbook = new S.Workbook();
        var styles = book.AddNewPart<WorkbookStylesPart>();
        styles.Stylesheet = BuildStyles();
        styles.Stylesheet.Save();
        var sheetPart = book.AddNewPart<WorksheetPart>();
        var sheet = sheetPart.Worksheet = new S.Worksheet();
        if (_widths.Count != 0)
            sheet.Append(new S.Columns(_widths.Select((w, i) => new S.Column
            {
                Min = (uint)i + 1, Max = (uint)i + 1, Width = w, CustomWidth = true
            })));
        sheet.Append(new S.SheetData(_rows.Select(r => r.CloneNode(true))));
        if (_widths.Count > 1 && _fullWidthRows.Count > 0)
            sheet.Append(new S.MergeCells(_fullWidthRows.Select(i => new S.MergeCell
                { Reference = $"A{i}:{ColumnName(_widths.Count - 1)}{i}" })));
        sheet.Save();
        book.Workbook.Append(new S.Sheets(new S.Sheet { Id = book.GetIdOfPart(sheetPart), SheetId = 1U, Name = "Отчёт" }));
        book.Workbook.Save();
    }

    private void AddHeading(string text, bool title)
    {
        int index = _rows.Count + 1;
        ValidateRowIndex(index);
        _rows.Add(new S.Row(TextCell(text, $"A{index}", title ? 1U : 0U)) { RowIndex = (uint)index });
        _fullWidthRows.Add(index);
    }

    private static void ValidateRowIndex(int index)
    {
        if (index > 1048576) throw new ArgumentException("Превышено число строк листа Excel.");
    }

    private static string ColumnName(int index)
    {
        string name = string.Empty;
        do
        {
            name = (char)('A' + index % 26) + name;
            index = index / 26 - 1;
        } while (index >= 0);
        return name;
    }

    private static S.Cell Cell(object? value, int column, int row, bool bold, bool header)
    {
        var reference = $"{ColumnName(column)}{row}";
        if (value is null)
            return new S.Cell { CellReference = reference, StyleIndex = bold ? 4U : 3U };
        if (value is DateTime || value is DateOnly)
        {
            var date = value is DateTime dt ? dt : ((DateOnly)value).ToDateTime(TimeOnly.MinValue);
            return NumericCell(date.ToOADate().ToString("R", CultureInfo.InvariantCulture), reference, bold ? 8U : 7U);
        }
        if (value is byte or sbyte or short or ushort or int or uint or long or ulong or decimal or float or double)
        {
            if ((value is double d && !double.IsFinite(d)) || (value is float f && !float.IsFinite(f)))
                throw new ArgumentException("Excel не поддерживает бесконечность и NaN.");
            return NumericCell(Convert.ToString(value, CultureInfo.InvariantCulture)!, reference, bold ? 6U : 5U);
        }
        return TextCell(Convert.ToString(value, CultureInfo.CurrentCulture) ?? string.Empty, reference,
            header ? 2U : bold ? 4U : 3U);
    }

    private static S.Cell TextCell(string value, string reference, uint style) =>
        new(new S.InlineString(new S.Text(value) { Space = SpaceProcessingModeValues.Preserve }))
        { CellReference = reference, DataType = S.CellValues.InlineString, StyleIndex = style };

    private static S.Cell NumericCell(string value, string reference, uint style) =>
        new(new S.CellValue(value)) { CellReference = reference, DataType = S.CellValues.Number, StyleIndex = style };

    private static S.Stylesheet BuildStyles()
    {
        static S.CellFormat Format(uint font, uint border, S.HorizontalAlignmentValues align, uint num = 0) =>
            new(new S.Alignment { Horizontal = align, Vertical = S.VerticalAlignmentValues.Center, WrapText = true })
            {
                FontId = font, FillId = 0U, BorderId = border, NumberFormatId = num, FormatId = 0U,
                ApplyAlignment = true, ApplyFont = font != 0, ApplyBorder = border != 0, ApplyNumberFormat = num != 0
            };
        var left = S.HorizontalAlignmentValues.Left;
        var center = S.HorizontalAlignmentValues.Center;
        var right = S.HorizontalAlignmentValues.Right;
        var thin = S.BorderStyleValues.Thin;
        return new S.Stylesheet(
            new S.NumberingFormats(new S.NumberingFormat { NumberFormatId = 164U, FormatCode = "dd.mm.yyyy" }) { Count = 1U },
            new S.Fonts(new S.Font(), new S.Font(new S.Bold())) { Count = 2U },
            new S.Fills(new S.Fill(new S.PatternFill { PatternType = S.PatternValues.None }),
                new S.Fill(new S.PatternFill { PatternType = S.PatternValues.Gray125 })) { Count = 2U },
            new S.Borders(new S.Border(), new S.Border(new S.LeftBorder { Style = thin }, new S.RightBorder { Style = thin },
                new S.TopBorder { Style = thin }, new S.BottomBorder { Style = thin }, new S.DiagonalBorder())) { Count = 2U },
            new S.CellStyleFormats(new S.CellFormat { NumberFormatId = 0U, FontId = 0U, FillId = 0U, BorderId = 0U }) { Count = 1U },
            new S.CellFormats(Format(0, 0, left), Format(1, 0, center), Format(1, 1, center), Format(0, 1, left),
                Format(1, 1, left), Format(0, 1, right), Format(1, 1, right), Format(0, 1, center, 164), Format(1, 1, center, 164)) { Count = 9U },
            new S.CellStyles(new S.CellStyle { Name = "Normal", FormatId = 0U, BuiltinId = 0U }) { Count = 1U });
    }
}
