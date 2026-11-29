using Microsoft.EntityFrameworkCore;
using OnlineStore.Application.Products;
using OnlineStore.Application.Products.Dtos;
using OnlineStore.Domain.Entities;

namespace OnlineStore.Infrastructure.Persistence.Repositories;

public sealed class ProductRepository(AppDbContext context) : IProductRepository
{
    public async Task<IReadOnlyList<ProductDto>> GetAllAsync(CancellationToken ct)
    {
        return await context.Products
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .Select(p => new ProductDto(
                p.Id,
                p.CategoryId,
                p.Name,
                p.Price,
                p.CreatedAt,
                p.UpdatedAt))
            .ToListAsync(ct);
    }

    public Task<Product?> GetByIdAsync(long id, CancellationToken ct)
    {
        return context.Products.SingleOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<IReadOnlyDictionary<long, decimal>> GetProductPricesAsync(
        long[] productIds, CancellationToken ct)
    {
        return await context.Products
            .AsNoTracking()
            .Where(product => productIds.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, product => product.Price, ct);
    }

    public Task<bool> CategoryExistsAsync(long id, CancellationToken ct)
    {
        return context.Categories.AnyAsync(c => c.Id == id, ct);
    }

    public Task<bool> IsUsedInOrdersAsync(long id, CancellationToken ct)
    {
        return context.OrderItems.AnyAsync(i => i.ProductId == id, ct);
    }

    public void Add(Product product)
    {
        context.Products.Add(product);
    }
    public void Remove(Product product)
    {
        context.Products.Remove(product);
    }
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return SaveChangesHelper.SaveAsync(context, ct);
    }
}
