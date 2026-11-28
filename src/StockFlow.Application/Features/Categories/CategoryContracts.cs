using StockFlow.Domain.Catalog;

namespace StockFlow.Application.Features.Categories;

public sealed record CategoryDto(Guid Id, string Name, string? Description);

public sealed record CategoryRequest(string Name, string? Description);

public static class CategoryMappings
{
    public static CategoryDto ToDto(this Category category) => new(category.Id, category.Name, category.Description);
}
