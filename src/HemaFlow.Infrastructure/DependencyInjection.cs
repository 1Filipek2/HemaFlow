using HemaFlow.Application;
using HemaFlow.Domain;
using Microsoft.AspNetCore.Identity;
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
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<HemaFlowDbContext>();
        await db.Database.MigrateAsync(ct);
        await DbSeed.SeedAsync(db, sp.GetRequiredService<TimeProvider>(),
            sp.GetRequiredService<DonationSettings>(),
            sp.GetRequiredService<ShelfLifeSettings>(), ct);
        await DbSeed.SeedUserAccountsAsync(db, sp.GetRequiredService<IPasswordHasher<UserAccount>>(), ct);
    }
}

public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<HemaFlowDbContext>
{
    public HemaFlowDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<HemaFlowDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=hemaflow;Username=hemaflow;Password=hemaflow")
            .UseSnakeCaseNamingConvention()
            .Options, new DesignTimeUser(), TimeProvider.System);

    private sealed class DesignTimeUser : ICurrentUser
    {
        public int? UserId => null;
        public int? BloodEstablishmentId => null;
        public int? HospitalId => null;
    }
}