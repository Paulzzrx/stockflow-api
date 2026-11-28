namespace StockFlow.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public const int MinimumSigningKeyLength = 32;

    public string Issuer { get; set; } = "StockFlow";

    public string Audience { get; set; } = "StockFlow.Api";

    /// <summary>
    /// HMAC-SHA256 signing key. Never stored in appsettings: provide it through user-secrets
    /// or the <c>Jwt__SigningKey</c> environment variable.
    /// </summary>
    public string SigningKey { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 15;

    public int RefreshTokenDays { get; set; } = 7;
}
