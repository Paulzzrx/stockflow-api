using System.Security.Cryptography;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace StockFlow.Infrastructure.Security;

/// <summary>
/// In Development only, generates an ephemeral signing key when none is configured so the API
/// runs out of the box. Tokens issued with it become invalid when the process restarts.
/// </summary>
internal sealed partial class DevelopmentSigningKeySetup(IHostEnvironment environment, ILogger<DevelopmentSigningKeySetup> logger)
    : IPostConfigureOptions<JwtOptions>
{
    public void PostConfigure(string? name, JwtOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.SigningKey) || !environment.IsDevelopment())
        {
            return;
        }

        options.SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        LogEphemeralKey(logger);
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "No JWT signing key configured. Using an ephemeral development key; set Jwt:SigningKey with user-secrets to keep tokens valid across restarts.")]
    private static partial void LogEphemeralKey(ILogger logger);
}

internal sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.SigningKey))
        {
            return ValidateOptionsResult.Fail(
                "Jwt:SigningKey is not configured. Set it with user-secrets or the Jwt__SigningKey environment variable.");
        }

        if (options.SigningKey.Length < JwtOptions.MinimumSigningKeyLength)
        {
            return ValidateOptionsResult.Fail(
                $"Jwt:SigningKey must be at least {JwtOptions.MinimumSigningKeyLength} characters long.");
        }

        return options.AccessTokenMinutes <= 0 || options.RefreshTokenDays <= 0
            ? ValidateOptionsResult.Fail("Jwt token lifetimes must be positive.")
            : ValidateOptionsResult.Success;
    }
}
