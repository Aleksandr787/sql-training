using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineStore.Domain.Entities;

namespace OnlineStore.Infrastructure.Persistence.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers", table =>
        {
            table.HasCheckConstraint(
                "ck_customers_first_name", "length(trim(first_name)) > 0"
            );

            table.HasCheckConstraint(
                "ck_customers_last_name", "length(trim(last_name)) > 0"
            );

            table.HasCheckConstraint(
                "ck_customers_email", "length(trim(email)) > 0"
            );

            table.HasCheckConstraint(
                "ck_customers_balance", "balance >= 0"
            );
        });

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .UseIdentityAlwaysColumn();

        builder.Property(x => x.FirstName)
            .HasColumnName("first_name")
            .IsRequired();

        builder.Property(x => x.LastName)
            .HasColumnName("last_name")
            .IsRequired();

        builder.Property(x => x.Email)
            .HasColumnName("email")
            .IsRequired();
        
        builder.HasIndex(x => x.Email)
            .IsUnique()
            .HasDatabaseName("ux_customers_email");
        
        builder.Property(x => x.Balance)
            .HasColumnName("balance")
            .HasPrecision(12, 2)
            .HasDefaultValue(0m);

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("now()");
    }
}