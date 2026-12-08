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

        builder.HasIndex(i => new { i.ListId, i.IsChecked, i.SortOrder });
    }
}
