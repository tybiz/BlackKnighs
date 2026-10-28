using Microsoft.EntityFrameworkCore;
using BlackKnights.Api.Endpoints;
using BlackKnights.Api.Extensions;
using BlackKnights.Api.Hubs;
using BlackKnights.Api.Middleware;
using BlackKnights.Application;
using BlackKnights.Application.Interfaces;
using BlackKnights.Infrastructure;
using BlackKnights.Infrastructure.Persistence;
using Scalar.AspNetCore;
using Serilog;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, loggerConfig) => loggerConfig
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext());

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");
var redisConnection = builder.Configuration["Redis:ConnectionString"]
    ?? throw new InvalidOperationException("Redis:ConnectionString is not configured.");
var enableDocs = builder.Configuration.GetValue<bool>("EnableSwagger");

builder.Services.AddBlackKnightsOpenApi();
builder.Services.AddHttpContextAccessor();

builder.Services.AddApplication(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

var jwtSecret = builder.Configuration["Jwt:Secret"]
                ?? throw new InvalidOperationException("Jwt:Secret is not configured.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
        // WebSockets can't send headers, so the hub takes the token from the query string.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments(GameHub.Path))
                    context.Token = token;
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSignalR(options => options.AddFilter<GameHubExceptionFilter>())
    .AddJsonProtocol(options =>
    {
        options.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        options.PayloadSerializerOptions.AllowOutOfOrderMetadataProperties = true;
    });
builder.Services.AddSingleton<IMatchNotifier, SignalRMatchNotifier>();

builder.Services.AddHealthChecks()
    .AddNpgSql(connectionString)
    .AddRedis(redisConnection);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

var app = builder.Build();

// Load and validate content now, so broken JSON fails the startup instead of the first match.
app.Services.GetRequiredService<IGameContent>();

//auto migrations because of docker
using var scope = app.Services.CreateScope();
var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
await db.Database.MigrateAsync();

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");

app.MapAuthEndpoints();
app.MapUserEndpoints();
app.MapGameEndpoints();
app.MapHub<GameHub>(GameHub.Path);

if (app.Environment.IsDevelopment() || enableDocs)
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options
        .WithTitle("Black Knights API")
        .AddPreferredSecuritySchemes("Bearer"));
    app.Logger.LogInformation("Scalar UI: http://127.0.0.1:8080/scalar/v1 ");
}

app.Run();
