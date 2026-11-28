using System.Net.Mail;

namespace OnlineStore.Domain.Entities;

public class Customer
{
    public long Id { get; private set; }
    public string FirstName { get; private set; }
    public string LastName { get; private set; }
    public string Email { get; private set; }
    public decimal Balance { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public Customer(string firstName, string lastName, string email)
    {
        FirstName = ValidateAndNormalizeName(firstName);
        LastName = ValidateAndNormalizeName(lastName);
        Email = ValidateAndNormalizeEmail(email);
        Balance = 0;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public void ChangeName(string firstName, string lastName)
    {
        var normalizedFirstName = ValidateAndNormalizeName(firstName);
        var normalizedLastName = ValidateAndNormalizeName(lastName);

        FirstName = normalizedFirstName;
        LastName = normalizedLastName;
    }

    public void ChangeEmail(string email)
    {
        Email = ValidateAndNormalizeEmail(email);
    }

    public void Deposit(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        Balance += amount;
    }

    public void Withdraw(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(amount);

        if (Balance < amount)
        {
            throw new InvalidOperationException("Insufficient funds.");
        }

        Balance -= amount;
    }

    private static string ValidateAndNormalizeName(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return name.Trim();
    }

    private static string ValidateAndNormalizeEmail(string email)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(email);

        email = email.Trim().ToLowerInvariant();

        if (email.Length > 254 ||
            !MailAddress.TryCreate(email, out var address) ||
            address.Address != email)
        {
            throw new ArgumentException("Invalid email address.", nameof(email));
        }

        return email;
    }
}