using OnlineStore.Application.Orders.Dtos;

namespace OnlineStore.Application.Orders;

public interface IOrderService
{
    Task<IReadOnlyList<OrderDto>> GetAllAsync(long? customerId, bool naive, CancellationToken ct);
    Task<OrderDto> GetByIdAsync(long id, CancellationToken ct);
    Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken ct);
    Task<OrderDto> UpdateAsync(long id, UpdateOrderRequest request, CancellationToken ct);
    Task DeleteAsync(long id, CancellationToken ct);
}
