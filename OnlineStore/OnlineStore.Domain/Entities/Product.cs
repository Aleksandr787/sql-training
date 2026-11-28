namespace OnlineStore.Domain.Entities;

public class Product
{
    public long Id { get; private set; }
    public long CategoryId { get; private set; }
    public string Name { get; private set; }
    public decimal Price { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    public Product(long categoryId, string name, decimal price)
    {
        CategoryId = ValidateCategoryId(categoryId);
        Name = ValidateAndNormalizeName(name);
        Price = ValidatePrice(price);
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void Rename(string name)
    {
        Name = ValidateAndNormalizeName(name);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void ChangePrice(decimal price)
    {
        Price = ValidatePrice(price);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void ChangeCategory(long categoryId)
    {
        CategoryId = ValidateCategoryId(categoryId);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private static string ValidateAndNormalizeName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return name.Trim();
    }

    private static decimal ValidatePrice(decimal price)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(price);

        return price;
    }

    private static long ValidateCategoryId(long categoryId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(categoryId);

        return categoryId;
    }
}