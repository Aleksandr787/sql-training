namespace OnlineStore.Application.Orders.Dtos;

public sealed record UpdateOrderRequest(
    IReadOnlyList<OrderItemRequest> Items
);
