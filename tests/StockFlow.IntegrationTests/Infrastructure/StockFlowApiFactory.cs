using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using StockFlow.Application.Features.Auth;
using StockFlow.Domain.Users;

namespace StockFlow.IntegrationTests.Infrastructure;

/// <summary>
/// Hosts the real API in memory against a private shared-cache SQLite in-memory database.
/// The signing key and the demo password are random per factory, so no credentials live in the repository.
/// </summary>
public class StockFlowApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString = $"Data Source=stockflow-tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
    private readonly SqliteConnection _keepAliveConnection;

    public StockFlowApiFactory()
    {
        // The in-memory database lives as long as at least one connection stays open.
        _keepAliveConnection = new SqliteConnection(_connectionString);
        _keepAliveConnection.Open();
    }

    public string DemoPassword { get; } = $"Tst-{Convert.ToHexString(RandomNumberGenerator.GetBytes(8))}-a1";

    protected virtual int AuthPermitLimit => 1000;

    public async Task<HttpClient> CreateClientForAsync(UserRole role)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/v1/auth/login", new LoginRequest(DemoEmail(role), DemoPassword), HttpJson.Options);
        var auth = await response.ReadAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        return client;
    }

    public static string DemoEmail(UserRole role) => $"{role.ToString().ToLowerInvariant()}@stockflow.local";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Sqlite", _connectionString);
        builder.UseSetting("Database:Provider", "Sqlite");
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "true");
        builder.UseSetting("DemoSeed:Enabled", "true");
        builder.UseSetting("DemoSeed:IncludeSampleData", "false");
        builder.UseSetting("DemoSeed:Password", DemoPassword);
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));
        builder.UseSetting("RateLimiting:Auth:PermitLimit", AuthPermitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _keepAliveConnection.Dispose();
        }
    }
}
