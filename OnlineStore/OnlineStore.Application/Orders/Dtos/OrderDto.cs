namespace OnlineStore.Application.Orders.Dtos;

public sealed record OrderDto(
    long Id,
    long CustomerId,
    DateTimeOffset CreatedAt,
    IReadOnlyCollection<OrderItemDto> Items
);
