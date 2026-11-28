using System;

namespace OnlineStore.Domain.Entities;

public class Category
{
    public long Id { get; private set; }
    public string Name { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Category(string name)
    {
        Name = ValidateAndNormalizeName(name);
        CreatedAt = DateTimeOffset.UtcNow;
    }

    private static string ValidateAndNormalizeName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return name.Trim();
    }
}