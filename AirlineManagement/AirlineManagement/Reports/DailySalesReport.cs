using System.Globalization;
using AirlineManagement.Reports.Builders;
using AirlineManagement.Repositories.Interfaces;
using Microsoft.Extensions.Logging;

namespace AirlineManagement.Reports;

public sealed class DailySalesReport(ITicketSaleItemRepository sales, IFlightRepository flights,
    ILogger<DailySalesReport> logger)
{
    public bool Generate(string path, DateOnly date)
    {
        logger.LogInformation("Формирование отчёта PDF по продажам за {Date}", date);
        try
        {
            var groups = sales.ReadTicketSaleItems().Where(s => s.SaleDate == date && s.TicketsSold > 0)
                .GroupBy(s => s.FlightId)
                .Select(g => new { FlightId = g.Key, Tickets = g.Sum(s => (long)s.TicketsSold) })
                .OrderByDescending(g => g.Tickets).ThenBy(g => g.FlightId).ToArray();
            if (groups.Length == 0)
            {
                logger.LogInformation("Отчёт PDF не сохранён: нет проданных билетов за {Date}", date);
                return false;
            }

            var labels = flights.ReadFlights().ToDictionary(f => f.Id, f => $"{f.FlightNumber} — {f.Destination} (код {f.Id})");
            var data = groups.Select(g => (Label: labels[g.FlightId], Value: (double)g.Tickets)).ToArray();
            var builder = new PdfBuilder();
            builder.AddTitle("Продажа билетов по рейсам");
            builder.AddText($"Дата: {date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture)}");
            builder.AddText($"Всего продано билетов: {groups.Sum(g => g.Tickets)}");
            builder.AddPieChart("Распределение проданных билетов", data);
            ReportFile.Save(path, ".pdf", builder.Save);
            logger.LogInformation("Отчёт PDF сохранён: {FileName}; дата: {Date}; рейсов: {Count}", Path.GetFileName(path), date, groups.Length);
            return true;
        }
        catch (Exception error)
        {
            logger.LogError("Не удалось сформировать отчёт PDF за {Date}; ошибка: {ErrorType}", date, error.GetType().Name);
            throw;
        }
    }
}
