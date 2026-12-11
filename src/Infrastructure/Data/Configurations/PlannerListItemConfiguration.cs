using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Configurations;

/// <summary>
/// Provides the Entity Framework configuration for the <see cref="PlannerListItem"/> entity.
/// </summary>
public class PlannerListItemConfiguration : IEntityTypeConfiguration<PlannerListItem>
{
    /// <summary>
    /// Configures the <see cref="PlannerListItem"/> entity type for Entity Framework.
    /// </summary>
    /// <param name="builder">The builder to be used to configure the entity type.</param>
    public void Configure(EntityTypeBuilder<PlannerListItem> builder)
    {
        builder.Property(i => i.Text)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(i => i.Quantity)
            .HasPrecision(12, 3);

        builder.Property(i => i.Unit)
            .HasMaxLength(20);

        builder.Property(i => i.Price)
            .HasPrecision(18, 2);

        builder.Property(i => i.Currency)
            .HasMaxLength(3)
            .IsFixedLength();

        builder.Property(i => i.Url)
            .HasMaxLength(2048);

        builder.Property(i => i.ImageUrl)
            .HasMaxLength(2048);

        builder.Property(i => i.Priority)
            .HasConversion<string>()
            .HasMaxLength(10);

        builder.Property(i => i.Category)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(i => i.Aisle)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(i => i.DoneNote)
            .HasMaxLength(1000);

        builder.HasOne<Event>()
            .WithMany()
            .HasForeignKey(i => i.EventId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(i => new { i.ListId, i.IsChecked, i.SortOrder });
    }
}
