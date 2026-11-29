using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace FailSafe.WeatherMonitor.Data;

public class WeatherDbContextFactory
    : IDesignTimeDbContextFactory<WeatherDbContext>
{
    public WeatherDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .Build();

        var connectionString =
            configuration.GetConnectionString("WeatherDatabase")
            ?? throw new InvalidOperationException(
                "Databasanslutningen saknas i appsettings.json.");

        var options = new DbContextOptionsBuilder<WeatherDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new WeatherDbContext(options);
    }
}
