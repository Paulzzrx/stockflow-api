using StockFlow.Application.Abstractions.Persistence;
using StockFlow.Application.Common;
using StockFlow.Domain.Catalog;

namespace StockFlow.Application.Features.Categories;

public sealed class CategoryService(ICategoryRepository categories, IProductRepository products, IUnitOfWork unitOfWork)
{
    public async Task<IReadOnlyList<CategoryDto>> ListAsync(CancellationToken cancellationToken = default) =>
        (await categories.ListAsync(cancellationToken)).Select(category => category.ToDto()).ToList();

    public async Task<Result<CategoryDto>> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await categories.GetByIdAsync(id, cancellationToken);
        return category is null ? Error.NotFound("Category", id) : category.ToDto();
    }

    public async Task<Result<CategoryDto>> CreateAsync(CategoryRequest request, CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();
        if (await categories.ExistsAsync(c => c.Name == name, cancellationToken))
        {
            return DuplicateName(name);
        }

        var category = new Category(name, request.Description);
        categories.Add(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return category.ToDto();
    }

    public async Task<Result<CategoryDto>> UpdateAsync(Guid id, CategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await categories.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return Error.NotFound("Category", id);
        }

        var name = request.Name.Trim();
        if (await categories.ExistsAsync(c => c.Name == name && c.Id != id, cancellationToken))
        {
            return DuplicateName(name);
        }

        category.Update(name, request.Description);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return category.ToDto();
    }

    public async Task<Result> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await categories.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return Error.NotFound("Category", id);
        }

        if (await products.ExistsAsync(p => p.CategoryId == id, cancellationToken))
        {
            return Error.Conflict("category.in_use", "The category cannot be deleted because products still use it.");
        }

        categories.Remove(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    private static Error DuplicateName(string name) =>
        Error.Conflict("category.duplicate_name", $"A category named '{name}' already exists.");
}
