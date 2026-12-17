using System.Globalization;
using AirlineManagement.Reports.Builders;
using AirlineManagement.Repositories.Interfaces;
using Microsoft.Extensions.Logging;

namespace AirlineManagement.Reports;

public sealed class FlightOperationsReport(IFlightRepository flights, IFlightExecutionRepository executions,
    ITicketSaleItemRepository sales, ILogger<FlightOperationsReport> logger)
{
    private sealed record OperationRow(DateOnly Date, int Id, string Kind, int? Seats, int? Tickets, decimal? Revenue);

    public void Generate(string path, int flightId, DateOnly from, DateOnly to)
    {
        logger.LogInformation("Формирование отчёта Excel. Рейс: {FlightId}, период: {From} — {To}", flightId, from, to);
        try
        {
            if (from > to)
                throw new ArgumentException("Начало периода не может быть позже окончания.", nameof(from));
            var flight = flights.ReadFlightById(flightId)
                ?? throw new ArgumentException("Выбранный рейс не найден.", nameof(flightId));

            var flightDates = executions.ReadFlightExecutions().Where(e => e.FlightId == flightId)
                .Select(e => new OperationRow(DateOnly.FromDateTime(e.FlightDate), e.Id,
                    "Выполнение рейса", e.OccupiedSeats, null, null));
            var saleDates = sales.ReadTicketSaleItems().Where(s => s.FlightId == flightId && s.SaleDate.HasValue)
                .Select(s => new OperationRow(s.SaleDate!.Value, s.Id,
                    "Продажа билетов", null, s.TicketsSold, s.TicketsSold * s.PricePerTicket));
            var rows = flightDates.Concat(saleDates).Where(r => r.Date >= from && r.Date <= to)
                .OrderBy(r => r.Date).ThenBy(r => r.Kind, StringComparer.Ordinal).ThenBy(r => r.Id).ToArray();

            var builder = new ExcelBuilder();
            builder.AddTitle("Операции по рейсу");
            builder.AddText($"Рейс: {flight.FlightNumber} — {flight.Destination} (код {flight.Id})");
            builder.AddText($"Период: {FormatDate(from)} — {FormatDate(to)} (включительно)");
            if (rows.Length == 0)
                builder.AddText("За выбранный период операций нет.");
            builder.AddTable(["Дата", "Операция", "Занятые места", "Продано билетов", "Выручка, руб."],
                [16, 25, 19, 21, 22], rows.Select(r => new object?[] { r.Date, r.Kind, r.Seats, r.Tickets, r.Revenue }),
                ["Итого", null, rows.Sum(r => (long)(r.Seats ?? 0)), rows.Sum(r => (long)(r.Tickets ?? 0)), rows.Sum(r => r.Revenue ?? 0m)]);
            ReportFile.Save(path, ".xlsx", builder.Save);
            logger.LogInformation("Отчёт Excel сохранён: {FileName}; рейс: {FlightId}; операций: {Count}", Path.GetFileName(path), flightId, rows.Length);
        }
        catch (Exception error)
        {
            logger.LogError("Не удалось сформировать отчёт Excel. Рейс: {FlightId}, период: {From} — {To}; ошибка: {ErrorType}",
                flightId, from, to, error.GetType().Name);
            throw;
        }
    }

    private static string FormatDate(DateOnly date) => date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
}
