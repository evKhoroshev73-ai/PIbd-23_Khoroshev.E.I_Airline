using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using W = DocumentFormat.OpenXml.Wordprocessing;

namespace AirlineManagement.Reports.Builders;

public sealed class WordBuilder
{
    private readonly List<OpenXmlElement> _elements = [];

    public void AddTitle(string text) => _elements.Add(Paragraph(text, true));

    public void AddText(string text) => _elements.Add(Paragraph(text, false));

    public void AddTable(string[] headers, int[] widthsTwips, IEnumerable<string[]> rows)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(widthsTwips);
        ArgumentNullException.ThrowIfNull(rows);
        if (headers.Length == 0 || headers.Length != widthsTwips.Length || widthsTwips.Any(w => w <= 0))
            throw new ArgumentException("Для каждой колонки необходима положительная ширина.");

        var table = new W.Table();
        table.Append(new W.TableProperties(
            new W.TableWidth { Width = widthsTwips.Sum().ToString(CultureInfo.InvariantCulture), Type = W.TableWidthUnitValues.Dxa },
            new W.TableBorders(Border<W.TopBorder>(), Border<W.LeftBorder>(), Border<W.BottomBorder>(),
                Border<W.RightBorder>(), Border<W.InsideHorizontalBorder>(), Border<W.InsideVerticalBorder>()),
            new W.TableLayout { Type = W.TableLayoutValues.Fixed }));
        table.Append(new W.TableGrid(widthsTwips.Select(w => new W.GridColumn { Width = w.ToString(CultureInfo.InvariantCulture) })));
        var allRows = rows.Prepend(headers);
        table.Append(CreateRow(allRows.First(), widthsTwips, true));
        foreach (var row in allRows.Skip(1))
            table.Append(CreateRow(row, widthsTwips, false));
        _elements.Add(table);
    }

    public void Save(string path)
    {
        using var doc = WordprocessingDocument.Create(path, WordprocessingDocumentType.Document);
        var main = doc.AddMainDocumentPart();
        var body = new W.Body(_elements.Select(e => e.CloneNode(true)));
        body.Append(new W.SectionProperties(new W.PageSize { Width = 11906U, Height = 16838U },
            new W.PageMargin { Top = 1134, Bottom = 1134, Left = 1134U, Right = 1134U, Header = 500U, Footer = 500U, Gutter = 0U }));
        main.Document = new W.Document(body);
        main.Document.Save();
    }

    private static T Border<T>() where T : W.BorderType, new() =>
        new() { Val = W.BorderValues.Single, Size = 6U, Color = "808080" };

    private static W.TableRow CreateRow(string[] row, int[] widths, bool header)
    {
        if (row is null || row.Length != widths.Length)
            throw new ArgumentException("Число значений не совпадает с числом колонок.");
        var result = new W.TableRow();
        if (header)
            result.Append(new W.TableRowProperties(new W.TableHeader()));
        result.Append(row.Select((v, i) => new W.TableCell(
            new W.TableCellProperties(new W.TableCellWidth { Width = widths[i].ToString(CultureInfo.InvariantCulture), Type = W.TableWidthUnitValues.Dxa }),
            Paragraph(v ?? string.Empty, header))));
        return result;
    }

    private static W.Paragraph Paragraph(string text, bool bold)
    {
        var run = new W.Run();
        if (bold)
            run.Append(new W.RunProperties(new W.Bold()));
        run.Append(new W.Text(text) { Space = SpaceProcessingModeValues.Preserve });
        return new W.Paragraph(run);
    }
}
