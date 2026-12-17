using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using O.DND.TA.Database.Models;

namespace O.DND.TA.Database;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDatabaseServices(this IServiceCollection services, IConfiguration configuration)
    {
        var conn = configuration.GetConnectionString("DefaultConnection") ?? Environment.GetEnvironmentVariable("Database__ConnectionString");
        if (!string.IsNullOrWhiteSpace(conn))
        {
            services.AddDbContext<AppDbContext>(opts => opts.UseSqlServer(conn));
        }
        else
        {
            // If no connection string provided, register in-memory DB for development convenience
            services.AddDbContext<AppDbContext>(opts => opts.UseInMemoryDatabase("O.DND.TA.Dev"));
        }
        return services;
    }
}
