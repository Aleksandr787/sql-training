namespace OnlineStore.Application.Products.Dtos;

public sealed record ProductDto(
    long Id,
    long CategoryId,
    string Name,
    decimal Price,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt
);
