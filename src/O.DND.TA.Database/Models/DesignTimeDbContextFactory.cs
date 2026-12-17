using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;
using System.IO;

namespace O.DND.TA.Database.Models;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var builder = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(Directory.GetCurrentDirectory(), "appsettings.json"), optional: true);

        var config = builder.Build();
        var conn = config.GetConnectionString("DefaultConnection") ?? Environment.GetEnvironmentVariable("Database__ConnectionString");

        if (string.IsNullOrWhiteSpace(conn))
        {
            conn = "Server=(localdb)\\MSSQLLocalDB;Database=O_DND_TA;Trusted_Connection=True;";
        }

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseSqlServer(conn);
        return new AppDbContext(optionsBuilder.Options);
    }
}
