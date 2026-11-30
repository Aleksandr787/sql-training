using System.Globalization;
using OnlineStore.Application.Common;
using OnlineStore.Application.Common.Caching;
using OnlineStore.Application.Orders.Dtos;
using OnlineStore.Application.Products;
using OnlineStore.Domain.Entities;

namespace OnlineStore.Application.Orders;

public sealed class OrderService(
    IOrderRepository orderRepository,
    IProductRepository productRepository,
    ICacheService cache) : IOrderService
{
    public Task<IReadOnlyList<OrderDto>> GetAllAsync(long? customerId, bool optimized, CancellationToken ct)
    {
        if (customerId <= 0)
        {
            throw new InvalidRequestException("CustomerId must be positive.");
        }
        
        return orderRepository.GetAllAsync(customerId, optimized, ct);
    }

    public async Task<OrderDto> GetByIdAsync(long id, CancellationToken ct)
    {
        return ToDto(await FindAsync(id, ct));
    }

    public async Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken ct)
    {
        ValidateItems(request.Items);
        if (request.CustomerId <= 0 || !await orderRepository.CustomerExistsAsync(request.CustomerId, ct))
        {
            throw new InvalidRequestException($"Customer {request.CustomerId} does not exist.");
        }

        var order = new Order(request.CustomerId);
        await orderRepository.ExecuteInTransactionAsync(async token =>
        {
            orderRepository.Add(order);
            // Intentionally flush the order before validating product existence:
            // demonstrate an actual database rollback.
            await orderRepository.SaveChangesAsync(token);

            var prices = await GetPricesAsync(request.Items.Select(i => i.ProductId), token);
            foreach (var item in request.Items)
            {
                order.AddItem(item.ProductId, item.Quantity, prices[item.ProductId]);
            }

            await orderRepository.SaveChangesAsync(token);
        }, ct);

        await InvalidateReportsAsync(order.CreatedAt, ct);

        return ToDto(order);
    }

    public async Task<OrderDto> UpdateAsync(long id, UpdateOrderRequest request, CancellationToken ct)
    {
        ValidateItems(request.Items);
        var order = await FindAsync(id, ct);
        var existing = order.OrderItems.ToDictionary(i => i.ProductId);
        var requested = request.Items.ToDictionary(i => i.ProductId);
        var newItems = request.Items
            .Where(i => !existing.ContainsKey(i.ProductId))
            .ToArray();

        var prices = await GetPricesAsync(newItems.Select(i => i.ProductId), ct);

        var removed = existing.Values
            .Where(i => !requested.ContainsKey(i.ProductId))
            .ToArray();

        foreach (var item in removed)
        {
            order.RemoveItem(item.Id);
        }

        orderRepository.RemoveItems(removed);

        foreach (var item in request.Items)
        {
            if (existing.TryGetValue(item.ProductId, out var current))
            {
                if (current.Quantity != item.Quantity)
                {
                    order.ChangeItemQuantity(current.Id, item.Quantity);
                }
            }
            else
            {
                order.AddItem(item.ProductId, item.Quantity, prices[item.ProductId]);
            }
        }

        await orderRepository.SaveChangesAsync(ct);
        await InvalidateReportsAsync(order.CreatedAt, ct);

        return ToDto(order);
    }

    public async Task DeleteAsync(long id, CancellationToken ct)
    {
        var order = await FindAsync(id, ct);
        orderRepository.Remove(order);
        await orderRepository.SaveChangesAsync(ct);
        await InvalidateReportsAsync(order.CreatedAt, ct);
    }

    private async Task InvalidateReportsAsync(DateTimeOffset createdAt, CancellationToken ct)
    {
        var orderDate = DateOnly.FromDateTime(createdAt.UtcDateTime);
        var keys = await cache.GetKeysAsync("report:top-customers:*", ct);

        foreach (var key in keys)
        {
            var parts = key.Split(':');
            if (parts.Length != 5)
            {
                continue;
            }

            if (!DateOnly.TryParseExact(parts[2], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var from) ||
                !DateOnly.TryParseExact(parts[3], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var to))
            {
                continue;
            }

            if (orderDate >= from && orderDate <= to)
            {
                await cache.RemoveAsync(key, ct);
            }
        }
    }

    private async Task<Order> FindAsync(long id, CancellationToken ct)
    {
        return await orderRepository.GetByIdAsync(id, ct)
            ?? throw new ResourceNotFoundException($"Order {id} was not found.");
    }

    private static void ValidateItems(IReadOnlyList<OrderItemRequest>? items)
    {
        if (items is null || items.Count == 0)
        {
            throw new InvalidRequestException("An order must contain at least one item.");
        }

        if (items.Any(i => i is null || i.ProductId <= 0 || i.Quantity <= 0))
        {
            throw new InvalidRequestException("ProductId and Quantity must be positive.");
        }

        if (items
            .Select(i => i.ProductId)
            .Distinct()
            .Count() != items.Count)
        {
            throw new InvalidRequestException("Duplicate products are not allowed.");
        }
    }

    private async Task<IReadOnlyDictionary<long, decimal>> GetPricesAsync(IEnumerable<long> ids, CancellationToken ct)
    {
        var productIds = ids
            .Distinct()
            .ToArray();
        if (productIds.Length == 0)
        {
            return new Dictionary<long, decimal>();
        }

        var prices = await productRepository.GetProductPricesAsync(productIds, ct);
        foreach (var id in productIds)
        {
            if (!prices.ContainsKey(id))
            {
                throw new InvalidRequestException($"Product {id} does not exist.");
            }
        }

        return prices;
    }

    private static OrderDto ToDto(Order order)
    {
        return new OrderDto(
            order.Id,
            order.CustomerId,
            order.CreatedAt,
            order.OrderItems
                .Select(item => new OrderItemDto(
                    item.Id,
                    item.ProductId,
                    item.Quantity,
                    item.UnitPrice))
                .ToArray());
    }
}
