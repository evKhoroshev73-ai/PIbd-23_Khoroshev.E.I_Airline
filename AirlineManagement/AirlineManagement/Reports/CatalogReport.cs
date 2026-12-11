using System.Globalization;
using AirlineManagement.Forms;
using AirlineManagement.Reports.Builders;
using AirlineManagement.Repositories.Interfaces;
using Microsoft.Extensions.Logging;

namespace AirlineManagement.Reports;

public sealed class CatalogReport(IAirplaneRepository airplanes, IEmployeeRepository employees,
    IFlightRepository flights, ILogger<CatalogReport> logger)
{
    public void Generate(string path, CatalogSelection selection)
    {
        logger.LogInformation("Формирование отчёта Word. Выбранные справочники: {Catalogs}", selection);
        try
        {
            if (selection == CatalogSelection.None || (selection & ~CatalogSelection.All) != 0)
                throw new ArgumentException("Выберите хотя бы один из доступных справочников.", nameof(selection));

            var builder = new WordBuilder();
            if (selection.HasFlag(CatalogSelection.Airplanes))
            {
                builder.AddTitle("Самолёты");
                var rows = airplanes.ReadAirplanes().OrderBy(a => a.Id)
                    .Select(a => new[] { Number(a.Id), a.Model, Number(a.Capacity) });
                builder.AddTable(["Код", "Модель", "Вместимость, мест"], [1000, 4300, 3000], rows);
            }
            if (selection.HasFlag(CatalogSelection.Employees))
            {
                builder.AddTitle("Сотрудники");
                var rows = employees.ReadEmployees().OrderBy(e => e.Id)
                    .Select(e => new[] { Number(e.Id), e.FullName, FormAction.EmployeePostLabel(e.Post) });
                builder.AddTable(["Код", "ФИО", "Должность"], [1000, 4300, 3000], rows);
            }
            if (selection.HasFlag(CatalogSelection.Flights))
            {
                builder.AddTitle("Рейсы");
                var rows = flights.ReadFlights().OrderBy(f => f.Id).Select(f => new[]
                {
                    Number(f.Id), f.FlightNumber, f.Destination,
                    f.DepartureTime.ToString(@"hh\:mm", CultureInfo.InvariantCulture),
                    f.ArrivalTime.ToString(@"hh\:mm", CultureInfo.InvariantCulture)
                });
                builder.AddTable(["Код", "Номер рейса", "Пункт назначения", "Вылет", "Прилёт"],
                    [800, 1650, 3250, 1300, 1300], rows);
            }
            ReportFile.Save(path, ".docx", builder.Save);
            logger.LogInformation("Отчёт Word сохранён: {FileName}; справочники: {Catalogs}", Path.GetFileName(path), selection);
        }
        catch (Exception error)
        {
            logger.LogError("Не удалось сформировать отчёт Word. Справочники: {Catalogs}; ошибка: {ErrorType}", selection, error.GetType().Name);
            throw;
        }
    }

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
