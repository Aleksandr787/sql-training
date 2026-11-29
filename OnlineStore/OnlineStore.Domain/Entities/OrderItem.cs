namespace OnlineStore.Domain.Entities;

public class OrderItem
{
    public long Id { get; private set; }
    public long OrderId { get; private set; }
    public long ProductId { get; private set; }
    public int Quantity { get; private set; }

    // I store UnitPrice to preserve the product price at the time of purchase.
    // However, I didn't take the product name into account.
    // Perhaps I should store it as well.
    public decimal UnitPrice { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    internal OrderItem(long productId, int quantity, decimal unitPrice)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(productId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ArgumentOutOfRangeException.ThrowIfNegative(unitPrice);

        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public decimal TotalPrice => Quantity * UnitPrice;

    internal void ChangeQuantity(int quantity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);

        Quantity = quantity;
    }
}