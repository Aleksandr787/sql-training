using OnlineStore.Domain.Entities;
using OnlineStore.Application.Orders.Dtos;

namespace OnlineStore.Application.Orders;

public interface IOrderRepository
{
    Task<IReadOnlyList<OrderDto>> GetAllAsync(long? customerId, bool naive, CancellationToken ct);
    Task<Order?> GetByIdAsync(long id, CancellationToken ct);
    Task<bool> CustomerExistsAsync(long id, CancellationToken ct);
    Task<IReadOnlyDictionary<long, decimal>> GetProductPricesAsync(long[] productIds, CancellationToken ct);
    void Add(Order order);
    void Remove(Order order);
    void RemoveItems(IEnumerable<OrderItem> items);
    Task SaveChangesAsync(CancellationToken ct);
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken ct);
}
