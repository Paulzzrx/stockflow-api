using System.Globalization;
using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Domain.Common;
using StockFlow.Domain.Products;

namespace StockFlow.Application.Features.Import;

/// <summary>
/// Imports products from CSV. Every row is validated independently: valid rows are imported,
/// invalid rows are reported with their line number, field and message, and never abort the import.
/// </summary>
public sealed class ProductImportService(
    IProductRepository products,
    ICategoryRepository categories,
    ISupplierRepository suppliers,
    IUnitOfWork unitOfWork)
{
    public const int MaxRows = 5000;

    private const string SkuColumn = "sku";
    private const string NameColumn = "name";
    private const string DescriptionColumn = "description";
    private const string CategoryColumn = "category";
    private const string SupplierColumn = "supplier";
    private const string UnitPriceColumn = "unit_price";
    private const string ReorderLevelColumn = "reorder_level";

    private static readonly string[] RequiredColumns =
        [SkuColumn, NameColumn, CategoryColumn, SupplierColumn, UnitPriceColumn, ReorderLevelColumn];

    public async Task<Result<ProductImportReport>> ImportAsync(Stream csv, CancellationToken cancellationToken = default)
    {
        using var reader = new StreamReader(csv);
        var records = CsvParser.Parse(reader).ToList();
        if (records.Count == 0)
        {
            return Error.Validation("file", "The CSV file is empty.");
        }

        var header = records[0].Fields
            .Select((name, index) => (Name: name.Trim().ToLowerInvariant(), Index: index))
            .GroupBy(column => column.Name)
            .ToDictionary(group => group.Key, group => group.First().Index);

        var missing = RequiredColumns.Where(column => !header.ContainsKey(column)).ToList();
        if (missing.Count > 0)
        {
            return Error.Validation("file", $"The CSV header is missing required columns: {string.Join(", ", missing)}.");
        }

        var rows = records.Skip(1).ToList();
        if (rows.Count > MaxRows)
        {
            return Error.Validation("file", $"The CSV file can contain at most {MaxRows} rows.");
        }

        var lookup = await LoadLookupAsync(rows, header, cancellationToken);
        var errors = new List<ImportRowError>();
        var imported = 0;

        foreach (var row in rows)
        {
            var rowErrors = new List<ImportRowError>();
            var product = TryCreateProduct(row, header, lookup, rowErrors);
            if (product is null)
            {
                errors.AddRange(rowErrors);
                continue;
            }

            lookup.Skus.Add(product.Sku);
            products.Add(product);
            imported++;
        }

        if (imported > 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var failedRows = errors.Select(error => error.Line).Distinct().Count();
        return new ProductImportReport(rows.Count, imported, failedRows, errors);
    }

    private static Product? TryCreateProduct(
        CsvRecord row, Dictionary<string, int> header, ImportLookup lookup, List<ImportRowError> errors)
    {
        string Field(string column) =>
            header.TryGetValue(column, out var index) && index < row.Fields.Count ? row.Fields[index].Trim() : string.Empty;

        void Fail(string column, string message) => errors.Add(new ImportRowError(row.LineNumber, column, message));

        var sku = Field(SkuColumn).ToUpperInvariant();
        if (!Sku.IsValid(sku))
        {
            Fail(SkuColumn, "SKU must be 3 to 32 characters long and contain only letters, digits or hyphens.");
        }
        else if (lookup.Skus.Contains(sku))
        {
            Fail(SkuColumn, $"SKU '{sku}' already exists.");
        }

        var name = Field(NameColumn);
        if (name.Length == 0)
        {
            Fail(NameColumn, "Name is required.");
        }
        else if (name.Length > Product.NameMaxLength)
        {
            Fail(NameColumn, $"Name must be at most {Product.NameMaxLength} characters.");
        }

        var description = Field(DescriptionColumn);
        if (description.Length > Product.DescriptionMaxLength)
        {
            Fail(DescriptionColumn, $"Description must be at most {Product.DescriptionMaxLength} characters.");
        }

        if (!lookup.CategoryIds.TryGetValue(Field(CategoryColumn), out var categoryId))
        {
            Fail(CategoryColumn, $"Category '{Field(CategoryColumn)}' does not exist.");
        }

        if (!lookup.SupplierIds.TryGetValue(Field(SupplierColumn), out var supplierId))
        {
            Fail(SupplierColumn, $"Supplier '{Field(SupplierColumn)}' does not exist.");
        }

        var price = Money.Zero;
        if (!decimal.TryParse(Field(UnitPriceColumn), NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
        {
            Fail(UnitPriceColumn, "Unit price must be a number such as 12.50.");
        }
        else if (amount < 0 || decimal.Round(amount, Money.DecimalPlaces) != amount)
        {
            Fail(UnitPriceColumn, "Unit price must be zero or positive with at most two decimal places.");
        }
        else
        {
            price = Money.From(amount);
        }

        if (!int.TryParse(Field(ReorderLevelColumn), NumberStyles.None, CultureInfo.InvariantCulture, out var reorderLevel))
        {
            Fail(ReorderLevelColumn, "Reorder level must be a whole number greater than or equal to zero.");
        }

        if (errors.Count > 0)
        {
            return null;
        }

        return new Product(sku, name, description, categoryId, supplierId, price, reorderLevel);
    }

    private async Task<ImportLookup> LoadLookupAsync(
        IReadOnlyList<CsvRecord> rows, Dictionary<string, int> header, CancellationToken cancellationToken)
    {
        var skuIndex = header[SkuColumn];
        var candidateSkus = rows
            .Where(row => skuIndex < row.Fields.Count)
            .Select(row => row.Fields[skuIndex].Trim().ToUpperInvariant())
            .Where(Sku.IsValid)
            .Distinct()
            .ToList();

        var existingSkus = await products.GetExistingSkusAsync(candidateSkus, cancellationToken);
        var categoryIds = (await categories.ListAsync(cancellationToken))
            .ToDictionary(c => c.Name, c => c.Id, StringComparer.OrdinalIgnoreCase);
        var supplierIds = (await suppliers.ListAsync(cancellationToken))
            .ToDictionary(s => s.Name, s => s.Id, StringComparer.OrdinalIgnoreCase);

        return new ImportLookup(new HashSet<string>(existingSkus, StringComparer.Ordinal), categoryIds, supplierIds);
    }

    private sealed record ImportLookup(
        HashSet<string> Skus, Dictionary<string, Guid> CategoryIds, Dictionary<string, Guid> SupplierIds);
}
