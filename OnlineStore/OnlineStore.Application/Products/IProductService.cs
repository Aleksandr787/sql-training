using OnlineStore.Application.Products.Dtos;

namespace OnlineStore.Application.Products;

public interface IProductService
{
    Task<IReadOnlyList<ProductDto>> GetAllAsync(CancellationToken ct);
    Task<ProductDto> GetByIdAsync(long id, CancellationToken ct);
    Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken ct);
    Task<ProductDto> UpdateAsync(long id, UpdateProductRequest request, CancellationToken ct);
    Task DeleteAsync(long id, CancellationToken ct);
}
