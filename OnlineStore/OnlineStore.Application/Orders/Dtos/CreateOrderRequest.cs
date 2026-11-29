namespace OnlineStore.Application.Orders.Dtos;

public sealed record CreateOrderRequest(
    long CustomerId,
    IReadOnlyList<OrderItemRequest> Items
);
