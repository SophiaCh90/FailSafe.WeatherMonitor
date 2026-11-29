using FailSafe.WeatherMonitor.Data;
using Microsoft.EntityFrameworkCore;
using Spectre.Console;

namespace FailSafe.WeatherMonitor.Services;

public class WeatherStatisticsService
{
    private readonly WeatherDbContext _context;

    public WeatherStatisticsService(WeatherDbContext context)
    {
        _context = context;
    }

    public async Task ShowAsync()
    {
        var stations = await _context.WeatherDataPoints
            .AsNoTracking()
            .Select(x => x.StationName)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync();

        if (stations.Count == 0)
        {
            AnsiConsole.MarkupLine(
                "[yellow]Det finns inga sparade mätningar ännu.[/]");
            return;
        }

        var stationTable = new Table()
            .Border(TableBorder.Rounded)
            .Title("Mätstationer")
            .AddColumn("[cyan]Stationsnamn[/]");

        foreach (string station in stations)
        {
            stationTable.AddRow(Markup.Escape(station));
        }

        AnsiConsole.Write(stationTable);

        string selectedStation = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("Vilken [green]station[/] vill du visa?")
                .PageSize(10)
                .AddChoices(stations));

        var measurements = await _context.WeatherDataPoints
            .AsNoTracking()
            .Where(x => x.StationName == selectedStation)
            .OrderBy(x => x.Timestamp)
            .ToListAsync();

        if (measurements.Count == 0)
        {
            AnsiConsole.MarkupLine(
                "[yellow]Stationen har inga mätningar kvar.[/]");
            return;
        }

        var measurementTable = new Table()
            .Border(TableBorder.Rounded)
            .Title(Markup.Escape(selectedStation))
            .AddColumn("[cyan]Tidpunkt[/]")
            .AddColumn("[cyan]Temperatur °C[/]")
            .AddColumn("[cyan]Luftfuktighet %[/]")
            .AddColumn("[cyan]Datakälla[/]");

        foreach (var measurement in measurements)
        {
            measurementTable.AddRow(
                measurement.Timestamp.ToString("yyyy-MM-dd HH:mm"),
                measurement.Temperature.ToString("F2"),
                measurement.Humidity.ToString("F1"),
                Markup.Escape(measurement.DataSource));
        }

        AnsiConsole.Write(measurementTable);

        double highest = measurements.Max(x => x.Temperature);
        double lowest = measurements.Min(x => x.Temperature);
        double average = measurements.Average(x => x.Temperature);

        var statisticsTable = new Table()
            .Border(TableBorder.Rounded)
            .Title("Temperaturstatistik")
            .AddColumn("[cyan]Antal mätningar[/]")
            .AddColumn("[red]Högsta °C[/]")
            .AddColumn("[blue]Lägsta °C[/]")
            .AddColumn("[green]Medel °C[/]");

        statisticsTable.AddRow(
            measurements.Count.ToString(),
            highest.ToString("F2"),
            lowest.ToString("F2"),
            average.ToString("F2"));

        AnsiConsole.Write(statisticsTable);
    }
}