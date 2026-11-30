namespace OnlineStore.Application.Reports.Dtos;

public sealed record TopCustomerDto(
    long CustomerId,
    string FirstName,
    string LastName,
    decimal TotalRevenue
);
