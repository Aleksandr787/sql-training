using Microsoft.EntityFrameworkCore;
using OnlineStore.Application.Orders;
using OnlineStore.Application.Orders.Dtos;
using OnlineStore.Domain.Entities;

namespace OnlineStore.Infrastructure.Persistence.Repositories;

public sealed class OrderRepository(AppDbContext context) : IOrderRepository
{
    public async Task<IReadOnlyList<OrderDto>> GetAllAsync(long? customerId, bool optimized, CancellationToken ct)
    {
        var query = context.Orders.AsNoTracking();
        if (customerId.HasValue)
        {
            query = query.Where(o => o.CustomerId == customerId.Value);
        }

        query = query.OrderBy(o => o.Id);

        if (optimized)
        {
            // Optimized: a single SQL query loads orders and their items together.
            var loaded = await query
                .Include(o => o.OrderItems)
                .AsSingleQuery()
                .ToListAsync(ct);
            return loaded
                .Select(o => new OrderDto(
                    o.Id,
                    o.CustomerId,
                    o.CreatedAt,
                    o.TotalPrice,
                    o.OrderItems
                        .OrderBy(i => i.Id)
                        .Select(i => new OrderItemDto(
                            i.Id,
                            i.ProductId,
                            i.Quantity,
                            i.UnitPrice,
                            i.TotalPrice))
                        .ToArray()))
                .ToArray();
        }

        // Intentionally inefficient: one order query + one item query per order (N+1).
        var orders = await query.ToListAsync(ct);
        var result = new List<OrderDto>(orders.Count);
        foreach (var order in orders)
        {
            var items = await context.OrderItems
                .AsNoTracking()
                .Where(i => i.OrderId == order.Id)
                .OrderBy(i => i.Id)
                .Select(i => new OrderItemDto(
                    i.Id,
                    i.ProductId,
                    i.Quantity,
                    i.UnitPrice,
                    i.Quantity * i.UnitPrice))
                .ToListAsync(ct);

            result.Add(new OrderDto(
                order.Id,
                order.CustomerId,
                order.CreatedAt,
                items.Sum(i => i.TotalPrice),
                items));
        }
        return result;
    }

    public Task<Order?> GetByIdAsync(long id, CancellationToken ct)
    {
        return context.Orders
            .Include(o => o.OrderItems)
            .SingleOrDefaultAsync(o => o.Id == id, ct);
    }

    public Task<bool> CustomerExistsAsync(long id, CancellationToken ct)
    {
        return context.Customers.AnyAsync(c => c.Id == id, ct);
    }

    public async Task<IReadOnlyDictionary<long, decimal>> GetProductPricesAsync(long[] productIds, CancellationToken ct)
    {
        return await context.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => p.Price, ct);
    }

    public void Add(Order order)
    {
        context.Orders.Add(order);
    }

    public void Remove(Order order)
    {
        context.OrderItems.RemoveRange(order.OrderItems);
        context.Orders.Remove(order);
    }

    public void RemoveItems(IEnumerable<OrderItem> items)
    {
        context.OrderItems.RemoveRange(items);
    }

    public Task SaveChangesAsync(CancellationToken ct)
    {
        return SaveChangesHelper.SaveAsync(context, ct);
    }

    public async Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken ct)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            await action(ct);
            await transaction.CommitAsync(ct);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            context.ChangeTracker.Clear();
            throw;
        }
    }
}
