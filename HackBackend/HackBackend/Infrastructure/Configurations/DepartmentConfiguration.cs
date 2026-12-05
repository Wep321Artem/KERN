using Domain.ModelsEntity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations;

/// <summary>
/// Схема дерева подразделений.
/// </summary>
public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    /// <summary>
    /// Задаёт связь со структурой и с родительским подразделением.
    /// </summary>
    public void Configure(EntityTypeBuilder<Department> builder)
    {
        builder.ToTable("Departments");
        builder.HasKey(department => department.Id);
        builder.Property(department => department.Name).HasMaxLength(300).IsRequired();

        builder.HasOne(department => department.Organization)
            .WithMany(organization => organization.Departments)
            .HasForeignKey(department => department.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(department => department.Parent)
            .WithMany(department => department.Children)
            .HasForeignKey(department => department.ParentDepartmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(department => new { department.OrganizationId, department.ParentDepartmentId, department.Name });
    }
}
