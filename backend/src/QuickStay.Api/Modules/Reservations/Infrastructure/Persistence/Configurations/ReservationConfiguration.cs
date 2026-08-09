using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using QuickStay.Api.Modules.Reservations.Domain.Entities;

namespace QuickStay.Api.Modules.Reservations.Infrastructure.Persistence.Configurations;

public class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable("reservations");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.TotalAmount).HasColumnType("numeric(10,2)");

        builder.HasIndex(x => new { x.HotelId, x.RoomTypeId, x.CheckInDate, x.CheckOutDate });

        // DomainEvents is an in-memory-only concept (AggregateRoot), never persisted.
        builder.Ignore(x => x.DomainEvents);
    }
}
