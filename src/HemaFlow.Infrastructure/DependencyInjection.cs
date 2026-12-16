using HemaFlow.Application;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.DependencyInjection;

namespace HemaFlow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<HemaFlowDbContext>(o => o
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention());
        services.AddScoped<IHemaFlowDbContext>(sp => sp.GetRequiredService<HemaFlowDbContext>());
        return services;
    }

    public static async Task InitializeDatabaseAsync(this IServiceProvider services,
        CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db =
            scope.ServiceProvider.GetRequiredService<HemaFlowDbContext>();
        await db.Database.MigrateAsync(ct);
    }
}

public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<HemaFlowDbContext>
{
    public HemaFlowDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<HemaFlowDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=hemaflow;Username=hemaflow;Password=hemaflow")
            .UseSnakeCaseNamingConvention()
            .Options);
}