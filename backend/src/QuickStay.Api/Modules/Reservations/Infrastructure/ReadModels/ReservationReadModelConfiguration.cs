using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace QuickStay.Api.Modules.Reservations.Infrastructure.ReadModels;

public class ReservationReadModelConfiguration : IEntityTypeConfiguration<ReservationReadModel>
{
    public void Configure(EntityTypeBuilder<ReservationReadModel> builder)
    {
        builder.ToTable("reservation_read_models");
        builder.HasKey(x => x.ReservationId);

        builder.Property(x => x.Status).HasMaxLength(20);
        builder.Property(x => x.CancellationReason).HasMaxLength(500);
        builder.Property(x => x.TotalAmount).HasColumnType("numeric(10,2)");

        // The query the API actually serves: "this user's reservations, most recent first".
        builder.HasIndex(x => new { x.UserId, x.CreatedAt });
    }
}
