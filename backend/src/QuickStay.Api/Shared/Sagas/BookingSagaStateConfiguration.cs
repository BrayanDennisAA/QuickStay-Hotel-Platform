using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace QuickStay.Api.Shared.Sagas;

public class BookingSagaStateConfiguration : IEntityTypeConfiguration<BookingSagaState>
{
    public void Configure(EntityTypeBuilder<BookingSagaState> builder)
    {
        builder.ToTable("saga_states");
        builder.HasKey(x => x.ReservationId);

        builder.Property(x => x.Amount).HasColumnType("numeric(10,2)");
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired(false);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.FailureReason).HasMaxLength(500);

        builder.HasIndex(x => x.Status);
    }
}
