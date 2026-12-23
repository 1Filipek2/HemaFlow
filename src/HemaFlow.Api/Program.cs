using System.Text.Json.Serialization;
using HemaFlow.Api.Auth;
using HemaFlow.Api.Http;
using HemaFlow.Application;
using HemaFlow.Domain;
using HemaFlow.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("HemaFlow")
                       ?? throw new InvalidOperationException("ConnectionStrings:HemaFlow is missing.");

var donation = builder.Configuration.GetSection("HemaFlow:Donation").Get<DonationSettings>() ?? new DonationSettings();
var shelfLife = builder.Configuration.GetSection("HemaFlow:ShelfLife").Get<ShelfLifeSettings>() ?? new ShelfLifeSettings();
var jwt = builder.Configuration.GetSection("HemaFlow:Jwt").Get<JwtSettings>()
          ?? throw new InvalidOperationException("HemaFlow:Jwt is missing.");

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(donation);
builder.Services.AddSingleton(shelfLife);
builder.Services.AddSingleton(jwt);
builder.Services.AddApplication();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, ClaimsCurrentUser>();
builder.Services.AddSingleton<JwtTokenIssuer>();
builder.Services.AddInfrastructure(connectionString);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = jwt.ValidationParameters();
    });
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var enumConverter = new JsonStringEnumConverter(allowIntegerValues: false);
builder.Services.AddControllers(o => o.Filters.Add<ETagFilter>())
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(enumConverter));
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(enumConverter));
builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ErrorCodes.ApplyCode);
builder.Services.AddExceptionHandler<HemaFlowExceptionHandler>();
builder.Services.AddOpenApi(o => o.AddDocumentTransformer<BearerSecurityTransformer>());

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.UseHttpsRedirection();

app.UseAuthentication();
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