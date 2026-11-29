namespace OnlineStore.Application.Products.Dtos;

public sealed record CreateProductRequest(
    long CategoryId,
    string Name,
    decimal Price
);
