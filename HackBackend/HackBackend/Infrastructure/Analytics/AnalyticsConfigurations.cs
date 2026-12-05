using Domain.Analytics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Analytics;

/// <summary>
/// Схема проекта.
/// </summary>
public class DimProjectConfiguration : IEntityTypeConfiguration<DimProject>
{
    /// <summary>
    /// Задаёт таблицу dim_project.
    /// </summary>
    public void Configure(EntityTypeBuilder<DimProject> builder)
    {
        builder.ToTable("dim_project");
        builder.HasKey(project => project.ProjectId);
        builder.Property(project => project.ProjectId).HasColumnName("project_id").ValueGeneratedOnAdd();
        builder.Property(project => project.OwnerUserId).HasColumnName("owner_user_id");
        builder.Property(project => project.Title).HasColumnName("title").HasMaxLength(300).IsRequired();
        builder.Property(project => project.OpenedAt).HasColumnName("opened_at");
        builder.HasIndex(project => project.OpenedAt);
    }
}

/// <summary>
/// Схема редакции.
/// </summary>
public class DimVersionConfiguration : IEntityTypeConfiguration<DimVersion>
{
    /// <summary>
    /// Задаёт таблицу dim_version и связь с проектом.
    /// </summary>
    public void Configure(EntityTypeBuilder<DimVersion> builder)
    {
        builder.ToTable("dim_version");
        builder.HasKey(version => version.VersionId);
        builder.Property(version => version.VersionId).HasColumnName("version_id").ValueGeneratedOnAdd();
        builder.Property(version => version.ProjectId).HasColumnName("project_id");
        builder.Property(version => version.SourceDocumentId).HasColumnName("source_document_id");
        builder.Property(version => version.VersionNo).HasColumnName("version_no");
        builder.Property(version => version.FileName).HasColumnName("file_name").HasMaxLength(500).IsRequired();
        builder.Property(version => version.FileHash).HasColumnName("file_hash").HasMaxLength(128).IsRequired();
        builder.Property(version => version.CreatedAt).HasColumnName("created_at");
        builder.HasIndex(version => new { version.ProjectId, version.VersionNo }).IsUnique();

        builder.HasOne<DimProject>()
            .WithMany()
            .HasForeignKey(version => version.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>
/// Схема прогона проверки.
/// </summary>
public class FactCheckConfiguration : IEntityTypeConfiguration<FactCheck>
{
    /// <summary>
    /// Задаёт таблицу fact_check и связь с редакцией.
    /// </summary>
    public void Configure(EntityTypeBuilder<FactCheck> builder)
    {
        builder.ToTable("fact_check");
        builder.HasKey(check => check.CheckId);
        builder.Property(check => check.CheckId).HasColumnName("check_id").ValueGeneratedOnAdd();
        builder.Property(check => check.VersionId).HasColumnName("version_id");
        builder.Property(check => check.CheckedAt).HasColumnName("checked_at");
        builder.Property(check => check.Checker).HasColumnName("checker").HasMaxLength(16).IsRequired();
        builder.Property(check => check.ModelStatus).HasColumnName("model_status").HasMaxLength(16).IsRequired();
        builder.Property(check => check.FindingCount).HasColumnName("finding_count");
        builder.Property(check => check.CriticalCount).HasColumnName("critical_count");
        builder.Property(check => check.HasFinding).HasColumnName("has_finding");
        builder.Property(check => check.HasCritical).HasColumnName("has_critical");
        builder.HasIndex(check => check.CheckedAt);

        builder.HasOne<DimVersion>()
            .WithMany()
            .HasForeignKey(check => check.VersionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>
/// Схема замечания.
/// </summary>
public class FactFindingConfiguration : IEntityTypeConfiguration<FactFinding>
{
    /// <summary>
    /// Задаёт таблицу fact_finding и связь с прогоном.
    /// </summary>
    public void Configure(EntityTypeBuilder<FactFinding> builder)
    {
        builder.ToTable("fact_finding");
        builder.HasKey(finding => finding.FindingId);
        builder.Property(finding => finding.FindingId).HasColumnName("finding_id").ValueGeneratedOnAdd();
        builder.Property(finding => finding.CheckId).HasColumnName("check_id");
        builder.Property(finding => finding.Code).HasColumnName("code").HasMaxLength(64).IsRequired();
        builder.Property(finding => finding.Severity).HasColumnName("severity").HasMaxLength(16).IsRequired();
        builder.Property(finding => finding.Source).HasColumnName("source").HasMaxLength(16).IsRequired();
        builder.Property(finding => finding.Message).HasColumnName("message").HasMaxLength(500).IsRequired();
        builder.HasIndex(finding => finding.Code);

        builder.HasOne<FactCheck>()
            .WithMany()
            .HasForeignKey(finding => finding.CheckId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>
/// Схема паспорта проверки.
/// </summary>
public class FactExtractionConfiguration : IEntityTypeConfiguration<FactExtraction>
{
    /// <summary>
    /// Задаёт таблицу fact_extraction. Один паспорт на прогон.
    /// </summary>
    public void Configure(EntityTypeBuilder<FactExtraction> builder)
    {
        builder.ToTable("fact_extraction");
        builder.HasKey(extraction => extraction.CheckId);
        builder.Property(extraction => extraction.CheckId).HasColumnName("check_id").ValueGeneratedNever();
        builder.Property(extraction => extraction.ActType).HasColumnName("act_type").HasMaxLength(200);
        builder.Property(extraction => extraction.EffectiveText).HasColumnName("effective_text").HasMaxLength(2000);
        builder.Property(extraction => extraction.EffectiveOn).HasColumnName("effective_on");
        builder.Property(extraction => extraction.HasFio).HasColumnName("has_fio");
        builder.Property(extraction => extraction.HasPosition).HasColumnName("has_position");
        builder.Property(extraction => extraction.HasSignature).HasColumnName("has_signature");
        builder.Property(extraction => extraction.HasDate).HasColumnName("has_date");
        builder.Property(extraction => extraction.HasNumber).HasColumnName("has_number");
        builder.Property(extraction => extraction.HasPlace).HasColumnName("has_place");
        builder.Property(extraction => extraction.HasBasis).HasColumnName("has_basis");
        builder.Property(extraction => extraction.SignerName).HasColumnName("signer_name").HasMaxLength(300);
        builder.Property(extraction => extraction.SignerPosition).HasColumnName("signer_position").HasMaxLength(300);
        builder.Property(extraction => extraction.SignatureStatus).HasColumnName("signature_status").HasMaxLength(32);
        builder.Property(extraction => extraction.RepealKind).HasColumnName("repeal_kind").HasMaxLength(16).IsRequired().HasDefaultValue("none");
        builder.Property(extraction => extraction.HasCofinancing).HasColumnName("has_cofinancing");
        builder.Property(extraction => extraction.ReadStatus).HasColumnName("read_status").HasMaxLength(32).IsRequired();

        builder.HasOne<FactCheck>()
            .WithOne()
            .HasForeignKey<FactExtraction>(extraction => extraction.CheckId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>
/// Схема решения согласующего.
/// </summary>
public class FactDecisionConfiguration : IEntityTypeConfiguration<FactDecision>
{
    /// <summary>
    /// Задаёт таблицу fact_decision и связи с проектом и редакцией.
    /// </summary>
    public void Configure(EntityTypeBuilder<FactDecision> builder)
    {
        builder.ToTable("fact_decision");
        builder.HasKey(decision => decision.DecisionId);
        builder.Property(decision => decision.DecisionId).HasColumnName("decision_id").ValueGeneratedOnAdd();
        builder.Property(decision => decision.ProjectId).HasColumnName("project_id");
        builder.Property(decision => decision.VersionId).HasColumnName("version_id");
        builder.Property(decision => decision.UserId).HasColumnName("user_id");
        builder.Property(decision => decision.RouteRoleId).HasColumnName("route_role_id").HasMaxLength(100);
        builder.Property(decision => decision.DecidedAt).HasColumnName("decided_at");
        builder.Property(decision => decision.Decision).HasColumnName("decision").HasMaxLength(16).IsRequired();
        builder.HasIndex(decision => decision.DecidedAt);

        builder.HasOne<DimProject>()
            .WithMany()
            .HasForeignKey(decision => decision.ProjectId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<DimVersion>()
            .WithMany()
            .HasForeignKey(decision => decision.VersionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>
/// Схема действия пользователя с документом.
/// </summary>
public class FactUserActivityConfiguration : IEntityTypeConfiguration<FactUserActivity>
{
    /// <summary>
    /// Задаёт таблицу fact_user_activity.
    /// </summary>
    public void Configure(EntityTypeBuilder<FactUserActivity> builder)
    {
        builder.ToTable("fact_user_activity");
        builder.HasKey(activity => activity.ActivityId);
        builder.Property(activity => activity.ActivityId).HasColumnName("activity_id").ValueGeneratedOnAdd();
        builder.Property(activity => activity.UserId).HasColumnName("user_id");
        builder.Property(activity => activity.FileName).HasColumnName("file_name").HasMaxLength(500).IsRequired();
        builder.Property(activity => activity.Action).HasColumnName("action").HasMaxLength(16).IsRequired();
        builder.Property(activity => activity.OccurredAt).HasColumnName("occurred_at");
        builder.HasIndex(activity => activity.UserId);
        builder.HasIndex(activity => activity.OccurredAt);
    }
}
