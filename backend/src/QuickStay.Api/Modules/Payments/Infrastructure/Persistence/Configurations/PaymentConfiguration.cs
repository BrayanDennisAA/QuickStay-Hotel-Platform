using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickStay.Api.Modules.Payments.Domain.Entities;

namespace QuickStay.Api.Modules.Payments.Infrastructure.Persistence.Configurations;

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Method).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.Amount).HasColumnType("numeric(10,2)");
        builder.Property(x => x.ProviderReference).HasMaxLength(200);

        builder.OwnsOne(x => x.Currency, currency =>
        {
            currency.Property(c => c.Code).HasColumnName("currency_code").HasMaxLength(3);
            currency.Property(c => c.Symbol).HasColumnName("currency_symbol").HasMaxLength(5);
            currency.Property(c => c.Name).HasColumnName("currency_name").HasMaxLength(50);
        });

        builder.Ignore(x => x.DomainEvents);
    }
}
