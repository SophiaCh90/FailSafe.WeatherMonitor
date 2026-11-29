using System.Globalization;
using System.Text.Json;
using FailSafe.WeatherMonitor.Data;
using FailSafe.WeatherMonitor.Models;
using Microsoft.EntityFrameworkCore;

namespace FailSafe.WeatherMonitor.Services;

public class WeatherApiService
{
    private readonly WeatherDbContext _context;

    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    public WeatherApiService(WeatherDbContext context)
    {
        _context = context;
    }

    public async Task<(WeatherDataPoint Measurement, bool Saved)>
        FetchAndSaveAsync()
    {
        const string url =
            "https://api.open-meteo.com/v1/forecast" +
            "?latitude=57.6832&longitude=11.9511" +
            "&current=temperature_2m,relative_humidity_2m" +
            "&timezone=Europe%2FStockholm";

        try
        {
            using var response = await Client.GetAsync(url);
            response.EnsureSuccessStatusCode();

            await using var stream =
                await response.Content.ReadAsStreamAsync();

            using var document =
                await JsonDocument.ParseAsync(stream);

            var root = document.RootElement;

            if (!root.TryGetProperty("current", out var current) ||
                !current.TryGetProperty("time", out var time) ||
                !current.TryGetProperty(
                    "temperature_2m", out var temperatureElement) ||
                !current.TryGetProperty(
                    "relative_humidity_2m", out var humidityElement))
            {
                throw new InvalidDataException(
                    "API-svaret saknar väderuppgifter.");
            }

            if (time.ValueKind != JsonValueKind.String ||
                !DateTime.TryParseExact(
                    time.GetString(),
                    "yyyy-MM-dd'T'HH:mm",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime timestamp))
            {
                throw new InvalidDataException(
                    "API-svaret har en ogiltig tidstämpel.");
            }

            if (temperatureElement.ValueKind != JsonValueKind.Number ||
                humidityElement.ValueKind != JsonValueKind.Number ||
                !temperatureElement.TryGetDouble(out double temperature) ||
                !humidityElement.TryGetDouble(out double humidity))
            {
                throw new InvalidDataException(
                    "API-svaret innehåller ogiltiga mätvärden.");
            }

            if (!double.IsFinite(temperature) ||
                !double.IsFinite(humidity) ||
                temperature < -90 || temperature > 60 ||
                humidity < 0 || humidity > 100)
            {
                throw new InvalidDataException(
                    "API-svaret innehåller orimliga mätvärden.");
            }

            var measurement = new WeatherDataPoint
            {
                StationName = "Goteborg_Avenyn",
                Timestamp = timestamp,
                Temperature = temperature,
                Humidity = humidity,
                DataSource = "API"
            };

            bool exists = await _context.WeatherDataPoints
                .AnyAsync(x =>
                    x.StationName == measurement.StationName &&
                    x.Timestamp == measurement.Timestamp);

            if (exists)
            {
                return (measurement, false);
            }

            await _context.WeatherDataPoints.AddAsync(measurement);
            await _context.SaveChangesAsync();

            return (measurement, true);
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException(
                "Kunde inte hämta väderdata. Kontrollera internetanslutningen.",
                ex);
        }
        catch (TaskCanceledException ex)
        {
            throw new InvalidOperationException(
                "Anropet tog för lång tid. Försök igen senare.",
                ex);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException(
                "Vädertjänsten skickade ett felaktigt JSON-svar.",
                ex);
        }
    }
}
