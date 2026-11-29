namespace OnlineStore.Application.Products.Dtos;

public sealed record UpdateProductRequest(
    long CategoryId,
    string Name,
    decimal Price
);
