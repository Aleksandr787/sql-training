using OnlineStore.Application.Common;
using OnlineStore.Application.Products.Dtos;
using OnlineStore.Domain.Entities;

namespace OnlineStore.Application.Products;

public sealed class ProductService(IProductRepository repository) : IProductService
{
    public Task<IReadOnlyList<ProductDto>> GetAllAsync(CancellationToken ct)
    {
        return repository.GetAllAsync(ct);
    }

    public async Task<ProductDto> GetByIdAsync(long id, CancellationToken ct)
    {
        return ToDto(await FindAsync(id, ct));
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken ct)
    {
        await ValidateAsync(request.CategoryId, request.Name, request.Price, ct);
        
        var product = new Product(
            request.CategoryId,
            request.Name,
            request.Price
        );
        
        repository.Add(product);
        await repository.SaveChangesAsync(ct);
        
        return ToDto(product);
    }

    public async Task<ProductDto> UpdateAsync(long id, UpdateProductRequest request, CancellationToken ct)
    {
        var product = await FindAsync(id, ct);
        await ValidateAsync(request.CategoryId, request.Name, request.Price, ct);
        
        product.ChangeCategory(request.CategoryId);
        product.Rename(request.Name);
        product.ChangePrice(request.Price);
        
        await repository.SaveChangesAsync(ct);
        
        return ToDto(product);
    }

    public async Task DeleteAsync(long id, CancellationToken ct)
    {
        var product = await FindAsync(id, ct);

        // For simplicity, hard deletion is restricted to unused products.
        // In a production environment, I'd prefer soft deletion or
        // or separate archive table for example. (in case if I want to load historical orders with items and products)
        if (await repository.IsUsedInOrdersAsync(id, ct))
        {
            throw new ResourceConflictException("Product is used in orders.");
        }

        repository.Remove(product);
        await repository.SaveChangesAsync(ct);
    }

    private async Task<Product> FindAsync(long id, CancellationToken ct)
    {
        return await repository.GetByIdAsync(id, ct)
            ?? throw new ResourceNotFoundException($"Product {id} was not found.");
    }

    private async Task ValidateAsync(long categoryId, string name, decimal price, CancellationToken ct)
    {
        if (categoryId <= 0 || string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidRequestException("CategoryId and Name are required.");
        }

        if (price < 0 || price > 9999999999.99m || decimal.Round(price, 2) != price)
        {
            throw new InvalidRequestException("Price must fit numeric(12,2) and be non-negative.");
        }

        if (!await repository.CategoryExistsAsync(categoryId, ct))
        {
            throw new InvalidRequestException($"Category {categoryId} does not exist.");
        }
    }

    private static ProductDto ToDto(Product p)
    {
        return new(
            p.Id,
            p.CategoryId,
            p.Name,
            p.Price,
            p.CreatedAt,
            p.UpdatedAt
        );
    }
}
