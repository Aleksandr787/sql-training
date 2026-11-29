namespace OnlineStore.Application.Orders.Dtos;

public sealed record OrderItemDto(
    long Id,
    long ProductId,
    int Quantity,
    decimal UnitPrice,
    string? ProductName = null
);
