using HemaFlow.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HemaFlow.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<BloodEstablishmentService>();
        services.AddScoped<HospitalService>();
        return services;
    }
}