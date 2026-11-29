using OnlineStore.Domain.Entities;
using OnlineStore.Application.Products.Dtos;

namespace OnlineStore.Application.Products;

public interface IProductRepository
{
    Task<IReadOnlyList<ProductDto>> GetAllAsync(CancellationToken ct);
    Task<Product?> GetByIdAsync(long id, CancellationToken ct);
    Task<IReadOnlyDictionary<long, decimal>> GetProductPricesAsync(long[] productIds, CancellationToken ct);
    Task<bool> CategoryExistsAsync(long id, CancellationToken ct);
    Task<bool> IsUsedInOrdersAsync(long id, CancellationToken ct);
    void Add(Product product);
    void Remove(Product product);
    Task SaveChangesAsync(CancellationToken ct);
}
