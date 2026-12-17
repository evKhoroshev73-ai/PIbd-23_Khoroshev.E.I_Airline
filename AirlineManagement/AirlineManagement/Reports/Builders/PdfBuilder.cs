using System.Globalization;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Shapes.Charts;
using MigraDoc.Rendering;

namespace AirlineManagement.Reports.Builders;

public sealed class PdfBuilder
{
    private readonly Document _document = new();
    private readonly Section _section;

    public PdfBuilder()
    {
        var normal = _document.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Arial";
        normal.Font.Size = Unit.FromPoint(11);
        _section = _document.AddSection();
        _section.PageSetup.PageFormat = PageFormat.A4;
        _section.PageSetup.LeftMargin = Unit.FromCentimeter(2);
        _section.PageSetup.RightMargin = Unit.FromCentimeter(2);
        _section.PageSetup.TopMargin = Unit.FromCentimeter(2);
        _section.PageSetup.BottomMargin = Unit.FromCentimeter(2);
    }

    public void AddTitle(string text)
    {
        var p = _section.AddParagraph(text);
        p.Format.Font.Bold = true;
        p.Format.Font.Size = Unit.FromPoint(16);
        p.Format.SpaceAfter = Unit.FromPoint(8);
        p.Format.KeepWithNext = true;
    }

    public void AddText(string text)
    {
        var p = _section.AddParagraph(text);
        p.Format.SpaceAfter = Unit.FromPoint(6);
    }

    public void AddPieChart(string title, IReadOnlyList<(string Label, double Value)> data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Any(d => string.IsNullOrWhiteSpace(d.Label) || !double.IsFinite(d.Value) || d.Value < 0))
            throw new ArgumentException("У каждой категории должны быть название и неотрицательное конечное значение.");
        var values = data.Where(d => d.Value > 0).ToArray();
        AddTitle(title);
        if (values.Length == 0)
        {
            AddText("Нет данных для построения диаграммы.");
            return;
        }

        var chart = _section.AddChart(ChartType.Pie2D);
        chart.Width = Unit.FromCentimeter(16.5);
        chart.Height = Unit.FromCentimeter(10);
        chart.Format.Font.Name = "Arial";
        chart.Format.Font.Size = Unit.FromPoint(10);
        chart.PlotArea.TopPadding = Unit.FromPoint(8);
        chart.PlotArea.BottomPadding = Unit.FromPoint(8);
        var series = chart.SeriesCollection.AddSeries();
        var x = chart.XValues.AddXSeries();
        bool compactLegend = values.Length <= 7 && values.All(d => d.Label.Length <= 20);
        var colors = new MigraDoc.DocumentObjectModel.Color[] { Colors.SteelBlue, Colors.DarkOrange, Colors.SeaGreen, Colors.MediumPurple,
            Colors.Goldenrod, Colors.IndianRed, Colors.Teal, Colors.SlateBlue, Colors.OliveDrab, Colors.Sienna };
        for (int i = 0; i < values.Length; i++)
        {
            var (label, value) = values[i];
            var point = series.Add(value);
            point.FillFormat.Color = colors[i % colors.Length];
            x.Add(label);
        }
        if (compactLegend)
            chart.RightArea.AddLegend();
        for (int i = 0; i < values.Length; i++)
        {
            var (label, value) = values[i];
            var p = _section.AddParagraph();
            var marker = p.AddFormattedText("■  ");
            marker.Font.Color = colors[i % colors.Length];
            p.AddText($"{label}: {value.ToString("G", CultureInfo.GetCultureInfo("ru-RU"))}");
            p.Format.SpaceAfter = Unit.FromPoint(3);
        }
    }

    public void Save(string path)
    {
        var renderer = new PdfDocumentRenderer { Document = _document };
        renderer.RenderDocument();
        using var pdf = renderer.PdfDocument;
        pdf.Save(path);
    }
}
