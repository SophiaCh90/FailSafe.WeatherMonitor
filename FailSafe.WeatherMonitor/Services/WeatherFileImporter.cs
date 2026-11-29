using System.Globalization;
using FailSafe.WeatherMonitor.Data;
using FailSafe.WeatherMonitor.Models;
using Microsoft.EntityFrameworkCore;

namespace FailSafe.WeatherMonitor.Services;

public class WeatherFileImporter
{
    private readonly WeatherDbContext _context;

    public WeatherFileImporter(WeatherDbContext context)
    {
        _context = context;
    }

    public async Task<(int Imported, int Rejected, int Duplicates)>
        ImportAsync(string filePath)
    {
        int imported = 0;
        int rejected = 0;
        int duplicates = 0;

        string logPath = Path.Combine(
            AppContext.BaseDirectory, "bad_data.log");

        using var reader = new StreamReader(filePath);

        string? header = await reader.ReadLineAsync();

        if (string.IsNullOrWhiteSpace(header))
        {
            throw new InvalidDataException("Filen saknar rubrikrad.");
        }

        char separator = header.Contains('\t')
            ? '\t'
            : header.Contains(';') ? ';' : ',';

        string[] expectedHeaders =
        {
            "StationName", "Timestamp", "Temperature", "Humidity"
        };

        string[] actualHeaders = header.Split(separator);

        if (!actualHeaders.Select(x => x.Trim())
            .SequenceEqual(expectedHeaders))
        {
            throw new InvalidDataException(
                "Filens kolumnrubriker har fel format.");
        }

        // false skriver över förra importens fellogg.
        await using var log = new StreamWriter(logPath, false);

        while (await reader.ReadLineAsync() is { } rawLine)
        {
            string[] fields = rawLine.Split(separator);

            if (!TryCreateMeasurement(fields, out var measurement))
            {
                await log.WriteLineAsync(rawLine);
                rejected++;
                continue;
            }

            bool exists = await _context.WeatherDataPoints
                .AnyAsync(x =>
                    x.StationName == measurement.StationName &&
                    x.Timestamp == measurement.Timestamp);

            if (exists)
            {
                duplicates++;
                continue;
            }

            await _context.WeatherDataPoints.AddAsync(measurement);
            await _context.SaveChangesAsync();

            imported++;
        }

        return (imported, rejected, duplicates);
    }

    private static bool TryCreateMeasurement(
        string[] fields,
        out WeatherDataPoint measurement)
    {
        measurement = new WeatherDataPoint();

        if (fields.Length != 4)
        {
            return false;
        }

        string station = fields[0].Trim();

        if (string.IsNullOrWhiteSpace(station) || station.Length > 100)
        {
            return false;
        }

        bool validDate = DateTime.TryParseExact(
            fields[1].Trim(),
            "yyyy-MM-dd HH:mm:ss",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateTime timestamp);

        bool validTemperature = TryParseNumber(
            fields[2], out double temperature);

        bool validHumidity = TryParseNumber(
            fields[3], out double humidity);

        if (!validDate || !validTemperature || !validHumidity)
        {
            return false;
        }

        if (temperature < -90 || temperature > 60 ||
            humidity < 0 || humidity > 100)
        {
            return false;
        }

        measurement = new WeatherDataPoint
        {
            StationName = station,
            Timestamp = timestamp,
            Temperature = temperature,
            Humidity = humidity,
            DataSource = "CSV-File"
        };

        return true;
    }

    private static bool TryParseNumber(string text, out double value)
    {
        string cleaned = text.Trim().Replace(',', '.');

        return double.TryParse(
            cleaned,
            NumberStyles.Float,
            CultureInfo.InvariantCulture,
            out value) && double.IsFinite(value);
    }
}