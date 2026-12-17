using AirlineManagement.Reports;

namespace AirlineManagement.Forms;

public sealed class DailySalesReportForm : Form
{
    public DailySalesReportForm(DailySalesReport report)
    {
        Text = "Продажи по рейсам — отчёт PDF";
        var date = ReportDialog.DateInput(DateTime.Today);
        var save = new Button { Text = "Сформировать отчёт" };
        FormLayout.ConfigureEditor(this, new Size(520, 230), save, ("Дата продажи:", date));
        save.Click += (_, _) =>
        {
            var day = DateOnly.FromDateTime(date.Value);
            ReportDialog.Save(this, $"Продажи за {day:yyyy-MM-dd}", "pdf", "Документ PDF", path => report.Generate(path, day));
        };
    }
}
