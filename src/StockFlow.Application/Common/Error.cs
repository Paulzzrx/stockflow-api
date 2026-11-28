namespace StockFlow.Application.Common;

/// <summary>
/// An expected failure of a use case. The API layer translates it into an RFC 7807 problem response.
/// </summary>
public sealed record Error(string Code, string Message, ErrorType Type)
{
    public IReadOnlyDictionary<string, string[]> ValidationErrors { get; init; } = new Dictionary<string, string[]>();

    public static Error NotFound(string resource, Guid id) =>
        new($"{resource.ToLowerInvariant()}.not_found", $"{resource} '{id}' was not found.", ErrorType.NotFound);

    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);

    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);

    public static Error Validation(string field, string message) =>
        new("validation_failed", message, ErrorType.Validation)
        {
            ValidationErrors = new Dictionary<string, string[]> { [field] = [message] },
        };
}
