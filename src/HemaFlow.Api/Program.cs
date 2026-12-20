using System.Text.Json.Serialization;
using HemaFlow.Api.Http;
using HemaFlow.Application;
using HemaFlow.Domain;
using HemaFlow.Infrastructure;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("HemaFlow")
                       ?? throw new InvalidOperationException("ConnectionStrings:HemaFlow is missing.");

var donation = builder.Configuration.GetSection("HemaFlow:Donation").Get<DonationSettings>() ?? new DonationSettings();
var shelfLife = builder.Configuration.GetSection("HemaFlow:ShelfLife").Get<ShelfLifeSettings>() ?? new ShelfLifeSettings();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(donation);
builder.Services.AddSingleton(shelfLife);
builder.Services.AddApplication();
builder.Services.AddScoped<ICurrentUser, FixedUser>();
builder.Services.AddInfrastructure(connectionString);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ErrorCodes.ApplyCode);
builder.Services.AddExceptionHandler<HemaFlowExceptionHandler>();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

try
{
    await app.Services.InitializeDatabaseAsync();
}
catch (Exception ex) when (DatabaseErrors.IsUnavailable(ex))
{
    app.Logger.LogCritical("Database is not available. Start it with: docker compose up -d --wait. Reason: {Reason}",
        ex.GetBaseException().Message);
    return 1;
}

app.Run();
return 0;