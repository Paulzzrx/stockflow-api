using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using StockFlow.Domain.Common;

namespace StockFlow.Infrastructure.Persistence.Converters;

/// <summary>
/// Stores money as an integer number of cents: exact on every provider and sortable in SQLite,
/// which has no native decimal type.
/// </summary>
internal sealed class MoneyToCentsConverter() : ValueConverter<Money, long>(
    money => money.ToCents(),
    cents => Money.FromCents(cents));
