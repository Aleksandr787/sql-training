namespace OnlineStore.Application.Orders.Dtos;

public sealed record OrderItemRequest(
    long ProductId,
    int Quantity
);
