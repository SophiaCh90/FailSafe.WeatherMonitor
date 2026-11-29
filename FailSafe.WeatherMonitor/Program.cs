using FailSafe.WeatherMonitor.Data;
using FailSafe.WeatherMonitor.Services;
using Spectre.Console;

try
{
    var factory = new WeatherDbContextFactory();

    await using var context =
        factory.CreateDbContext(Array.Empty<string>());

    var menu = new WeatherConsoleMenu(context);

    await menu.RunAsync();
}
catch (Exception ex)
{
    AnsiConsole.MarkupLine(
        "[red]Programmet kunde inte starta.[/]");

    AnsiConsole.WriteLine(ex.Message);
    AnsiConsole.WriteLine("Tryck på valfri tangent för att avsluta.");

    Console.ReadKey(true);
}
