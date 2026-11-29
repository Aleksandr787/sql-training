namespace OnlineStore.Domain.Entities;

public class Order
{
    public long Id { get; private set; }
    public long CustomerId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private readonly List<OrderItem> _orderItems = new();

    public IReadOnlyCollection<OrderItem> OrderItems => _orderItems.AsReadOnly();

    public decimal TotalPrice => _orderItems.Sum(item => item.TotalPrice);

    public Order(long customerId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(customerId);

        CustomerId = customerId;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void AddItem(long productId, int quantity, decimal unitPrice)
    {
        _orderItems.Add(new OrderItem(
            productId,
            quantity,
            unitPrice));
    }

    public void RemoveItem(long orderItemId)
    {
        var item = FindItem(orderItemId);

        _orderItems.Remove(item);
    }

    public void ChangeItemQuantity(long orderItemId, int quantity)
    {
        var item = FindItem(orderItemId);

        item.ChangeQuantity(quantity);
    }

    private OrderItem FindItem(long orderItemId)
    {
        return _orderItems.SingleOrDefault(x => x.Id == orderItemId)
            ?? throw new InvalidOperationException("Order item not found.");
    }
}
