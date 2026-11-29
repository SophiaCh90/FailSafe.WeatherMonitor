using FailSafe.WeatherMonitor.Models;
using Microsoft.EntityFrameworkCore;

namespace FailSafe.WeatherMonitor.Data;

public class WeatherDbContext : DbContext
{
    public WeatherDbContext(
        DbContextOptions<WeatherDbContext> options)
        : base(options)
    {
    }

    public DbSet<WeatherDataPoint> WeatherDataPoints
        => Set<WeatherDataPoint>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var measurement = modelBuilder.Entity<WeatherDataPoint>();

        measurement.HasKey(x => x.Id);

        measurement.Property(x => x.StationName)
            .IsRequired()
            .HasMaxLength(100);

        measurement.Property(x => x.DataSource)
            .IsRequired()
            .HasMaxLength(30);

        measurement.HasIndex(x => new
        {
            x.StationName,
            x.Timestamp
        }).IsUnique();
    }
}

