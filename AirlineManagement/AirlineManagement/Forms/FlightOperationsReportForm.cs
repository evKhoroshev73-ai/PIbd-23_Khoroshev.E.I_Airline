using AirlineManagement.Reports;
using AirlineManagement.Repositories.Interfaces;

namespace AirlineManagement.Forms;

public sealed class FlightOperationsReportForm : Form
{
    private sealed record FlightChoice(int Id, string Label);

    public FlightOperationsReportForm(FlightOperationsReport report, IFlightRepository flights)
    {
        Text = "Операции по рейсу — отчёт Excel";
        var flight = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = nameof(FlightChoice.Label) };
        var from = ReportDialog.DateInput(new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1));
        var to = ReportDialog.DateInput(DateTime.Today);
        var save = new Button { Text = "Сформировать отчёт", Enabled = false };
        FormLayout.ConfigureEditor(this, new Size(600, 300), save, ("Рейс:", flight), ("Начало периода:", from), ("Окончание периода:", to));
        Shown += (_, _) =>
        {
            if (!FormAction.Try(this, "Не удалось загрузить справочник рейсов.", () =>
            {
                flight.DataSource = flights.ReadFlights().OrderBy(f => f.FlightNumber).ThenBy(f => f.Id)
                    .Select(f => new FlightChoice(f.Id, $"{f.FlightNumber} — {f.Destination} (код {f.Id})")).ToList();
            })) return;
            save.Enabled = flight.SelectedItem is FlightChoice;
            if (!save.Enabled) ReportDialog.Warn(this, "Справочник рейсов пуст. Сначала добавьте рейс.");
        };
        save.Click += (_, _) =>
        {
            if (flight.SelectedItem is not FlightChoice choice) return;
            var first = DateOnly.FromDateTime(from.Value);
            var last = DateOnly.FromDateTime(to.Value);
            if (first > last)
            {
                ReportDialog.Warn(this, "Начало периода не может быть позже окончания.");
                return;
            }
            ReportDialog.Save(this, $"Операции по рейсу {choice.Id}", "xlsx", "Книга Excel", path =>
            {
                report.Generate(path, choice.Id, first, last);
                return true;
            });
        };
    }
}
