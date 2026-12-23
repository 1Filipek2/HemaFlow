using HemaFlow.Application.Import;
using HemaFlow.Application.Services;
using HemaFlow.Domain;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace HemaFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<BloodEstablishmentService>();
        services.AddScoped<HospitalService>();
        services.AddScoped<DonorService>();
        services.AddScoped<DonationService>();
        services.AddScoped<BloodUnitService>();
        services.AddScoped<BloodRequestService>();
        services.AddSingleton<IComponentCompatibility, RedCellCompatibility>();
        services.AddSingleton<IComponentCompatibility, PlasmaCompatibility>();
        services.AddScoped<AllocationService>();
        services.AddScoped<ChangeHistoryService>();
        services.AddScoped<ReportService>();
        services.AddScoped<StockAvailabilityService>();
        services.AddSingleton<DonorCsvParser>();
        services.AddScoped<DonorImportService>();
        services.AddSingleton<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
        services.AddScoped<AuthService>();
        return services;
    }
}