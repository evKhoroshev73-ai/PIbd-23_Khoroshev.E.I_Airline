namespace AirlineManagement.Reports;

[Flags]
public enum CatalogSelection
{
    None = 0,
    Airplanes = 1,
    Employees = 2,
    Flights = 4,
    All = Airplanes | Employees | Flights
}
