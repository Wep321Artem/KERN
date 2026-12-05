using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>
/// Схема единственного маршрута учреждения.
/// </summary>
public class DocumentRouteConfiguration : IEntityTypeConfiguration<DocumentRoute>
{
    /// <summary>
    /// Граф хранится одним JSON-документом.
    /// </summary>
    public void Configure(EntityTypeBuilder<DocumentRoute> builder)
    {
        builder.ToTable("DocumentRoutes");
        builder.HasKey(route => route.Id);
        builder.Property(route => route.Payload).HasColumnType("jsonb").IsRequired();
        builder.Property(route => route.UpdatedAt).IsRequired();
    }
}
