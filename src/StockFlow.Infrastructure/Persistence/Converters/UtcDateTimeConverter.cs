using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace StockFlow.Infrastructure.Persistence.Converters;

/// <summary>
/// All timestamps are stored in UTC and read back with <see cref="DateTimeKind.Utc"/>.
/// </summary>
internal sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc),
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
