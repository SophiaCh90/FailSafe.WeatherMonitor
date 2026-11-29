using FailSafe.WeatherMonitor.Data;
using Spectre.Console;

namespace FailSafe.WeatherMonitor.Services;

public class WeatherConsoleMenu
{
    private readonly WeatherDbContext _context;
    private readonly WeatherFileImporter _importer;
    private readonly WeatherApiService _api;
    private readonly WeatherStatisticsService _statistics;

    public WeatherConsoleMenu(WeatherDbContext context)
    {
        _context = context;
        _importer = new WeatherFileImporter(context);
        _api = new WeatherApiService(context);
        _statistics = new WeatherStatisticsService(context);
    }

    public async Task RunAsync()
    {
        while (true)
        {
            AnsiConsole.Clear();

            AnsiConsole.Write(
                new Rule("[cyan]FailSafe WeatherMonitor[/]"));

            string choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("Välj en [green]funktion[/]:")
                    .AddChoices(
                        "Importera historisk data från fil",
                        "Hämta live-data från API",
                        "Visa väderstatistik",
                        "Avsluta"));

            if (choice == "Avsluta")
            {
                AnsiConsole.MarkupLine(
                    "[green]Programmet avslutas. Hej då![/]");
                return;
            }

            try
            {
                switch (choice)
                {
                    case "Importera historisk data från fil":
                        await ImportFileAsync();
                        break;

                    case "Hämta live-data från API":
                        await FetchWeatherAsync();
                        break;

                    case "Visa väderstatistik":
                        await _statistics.ShowAsync();
                        break;
                }
            }
            catch (Exception ex)
            {
                // Ta bort osparade ändringar efter ett fel.
                _context.ChangeTracker.Clear();

                AnsiConsole.MarkupLine(
                    "[red]Åtgärden kunde inte slutföras.[/]");

                AnsiConsole.WriteLine(ex.Message);

                AnsiConsole.MarkupLine(
                    "[yellow]Programmet fortsätter. " +
                    "Kontrollera filen eller anslutningen och försök igen.[/]");
            }

            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine(
                "[grey]Tryck på valfri tangent för att återgå till menyn.[/]");

            Console.ReadKey(true);
        }
    }

    private async Task ImportFileAsync()
    {
        string filePath = Path.Combine(
            AppContext.BaseDirectory,
            "Files",
            "Väderdata i CSV-format (6).csv");

        AnsiConsole.MarkupLine("[cyan]Importerar väderdata...[/]");

        var result = await _importer.ImportAsync(filePath);

        var table = new Table()
            .Border(TableBorder.Rounded)
            .Title("Importresultat")
            .AddColumn("[green]Importerade[/]")
            .AddColumn("[red]Förkastade[/]")
            .AddColumn("[yellow]Dubbletter[/]");

        table.AddRow(
            result.Imported.ToString(),
            result.Rejected.ToString(),
            result.Duplicates.ToString());

        AnsiConsole.Write(table);

        AnsiConsole.WriteLine(
            "Felaktiga rader finns i bad_data.log i programmets utdatamapp.");
    }

    private async Task FetchWeatherAsync()
    {
        AnsiConsole.MarkupLine("[cyan]Hämtar aktuellt väder...[/]");

        var result = await _api.FetchAndSaveAsync();
        var measurement = result.Measurement;

        var table = new Table()
            .Border(TableBorder.Rounded)
            .Title("Aktuellt väder")
            .AddColumn("[cyan]Station[/]")
            .AddColumn("[cyan]Tidpunkt[/]")
            .AddColumn("[cyan]Temperatur °C[/]")
            .AddColumn("[cyan]Luftfuktighet %[/]");

        table.AddRow(
            Markup.Escape(measurement.StationName),
            measurement.Timestamp.ToString("yyyy-MM-dd HH:mm"),
            measurement.Temperature.ToString("F2"),
            measurement.Humidity.ToString("F1"));

        AnsiConsole.Write(table);

        AnsiConsole.MarkupLine(result.Saved
            ? "[green]Mätningen sparades i databasen.[/]"
            : "[yellow]Mätningen finns redan och sparades inte igen.[/]");
    }
}
