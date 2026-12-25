using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickBite.Domain.Customers;

namespace QuickBite.Infrastructure.Persistence.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();
        builder.Property(c => c.FullName).IsRequired(); // text: the brief sets no length limit
        builder.Property(c => c.Email)
            .HasConversion(email => email.Value, value => Email.Create(value))
            .HasMaxLength(Email.MaxLength)
            .IsRequired();
        builder.Property(c => c.PhoneNumber).HasMaxLength(Customer.PhoneNumberLength).IsRequired();
        builder.Property(c => c.JoinedAt).IsRequired();

        // Emails are stored lower-cased, so this unique index enforces "one email, one customer" in any case.
        builder.HasIndex(c => c.Email).IsUnique().HasDatabaseName("ix_customers_email");
    }
}
