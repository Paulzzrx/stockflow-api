using Microsoft.Extensions.Options;
using Scalar.AspNetCore;
using StockFlow.Api;
using StockFlow.Api.Endpoints;
using StockFlow.Application;
using StockFlow.Infrastructure;
using StockFlow.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApi(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("StockFlow API"));
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapStockFlowEndpoints();

if (app.Services.GetRequiredService<IOptions<DatabaseOptions>>().Value.ApplyMigrationsOnStartup)
{
    await app.Services.InitializeDatabaseAsync();
}

await app.RunAsync();

/// <summary>
/// Exposes the entry point to the integration tests' WebApplicationFactory.
/// </summary>
public partial class Program;
