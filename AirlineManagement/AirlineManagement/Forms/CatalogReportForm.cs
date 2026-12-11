using AirlineManagement.Reports;

namespace AirlineManagement.Forms;

public sealed class CatalogReportForm : Form
{
    private readonly CheckBox _airplanes = new() { Text = "Самолёты", AutoSize = true };
    private readonly CheckBox _employees = new() { Text = "Сотрудники", AutoSize = true };
    private readonly CheckBox _flights = new() { Text = "Рейсы", AutoSize = true };

    public CatalogReportForm(CatalogReport report)
    {
        Text = "Справочники — отчёт Word";
        var choices = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        choices.Controls.AddRange([_airplanes, _employees, _flights]);
        var save = new Button { Text = "Сформировать отчёт" };
        FormLayout.ConfigureEditor(this, new Size(540, 270), save, ("Справочники:", choices));
        save.Click += (_, _) =>
        {
            var selection = CatalogSelection.None;
            if (_airplanes.Checked) selection |= CatalogSelection.Airplanes;
            if (_employees.Checked) selection |= CatalogSelection.Employees;
            if (_flights.Checked) selection |= CatalogSelection.Flights;
            if (selection == CatalogSelection.None)
            {
                ReportDialog.Warn(this, "Выберите хотя бы один справочник.");
                return;
            }
            ReportDialog.Save(this, "Справочники", "docx", "Документ Word", path =>
            {
                report.Generate(path, selection);
                return true;
            });
        };
    }
}
