using Domain.Analytics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Analytics;

/// <summary>
/// Схема тематической метки.
/// </summary>
public class FactTopicConfiguration : IEntityTypeConfiguration<FactTopic>
{
    /// <summary>
    /// Задаёт таблицу fact_topic. Основная метка у прогона одна.
    /// </summary>
    public void Configure(EntityTypeBuilder<FactTopic> builder)
    {
        builder.ToTable("fact_topic");
        builder.HasKey(topic => topic.TopicId);
        builder.Property(topic => topic.TopicId).HasColumnName("topic_id").ValueGeneratedOnAdd();
        builder.Property(topic => topic.CheckId).HasColumnName("check_id");
        builder.Property(topic => topic.Label).HasColumnName("label").HasMaxLength(200).IsRequired();
        builder.Property(topic => topic.IsPrimary).HasColumnName("is_primary");
        builder.HasIndex(topic => topic.Label);
        builder.HasIndex(topic => topic.CheckId)
            .IsUnique()
            .HasFilter("is_primary")
            .HasDatabaseName("IX_fact_topic_one_primary");

        builder.HasOne<FactCheck>()
            .WithMany()
            .HasForeignKey(topic => topic.CheckId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>
/// Схема решения распорядительной части.
/// </summary>
public class FactOperativeItemConfiguration : IEntityTypeConfiguration<FactOperativeItem>
{
    /// <summary>
    /// Задаёт таблицу fact_operative_item.
    /// </summary>
    public void Configure(EntityTypeBuilder<FactOperativeItem> builder)
    {
        builder.ToTable("fact_operative_item");
        builder.HasKey(item => item.OperativeItemId);
        builder.Property(item => item.OperativeItemId).HasColumnName("operative_item_id").ValueGeneratedOnAdd();
        builder.Property(item => item.CheckId).HasColumnName("check_id");
        builder.Property(item => item.Kind).HasColumnName("kind").HasMaxLength(32).IsRequired();
        builder.Property(item => item.Text).HasColumnName("text").HasMaxLength(2000).IsRequired();
        builder.HasIndex(item => item.Kind);

        builder.HasOne<FactCheck>()
            .WithMany()
            .HasForeignKey(item => item.CheckId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>
/// Схема денежной суммы.
/// </summary>
public class FactAmountConfiguration : IEntityTypeConfiguration<FactAmount>
{
    /// <summary>
    /// Задаёт таблицу fact_amount.
    /// </summary>
    public void Configure(EntityTypeBuilder<FactAmount> builder)
    {
        builder.ToTable("fact_amount");
        builder.HasKey(amount => amount.AmountId);
        builder.Property(amount => amount.AmountId).HasColumnName("amount_id").ValueGeneratedOnAdd();
        builder.Property(amount => amount.CheckId).HasColumnName("check_id");
        builder.Property(amount => amount.FileName).HasColumnName("file_name").HasMaxLength(500).IsRequired();
        builder.Property(amount => amount.Value).HasColumnName("value").HasPrecision(18, 2);
        builder.Property(amount => amount.Currency).HasColumnName("currency").HasMaxLength(16).IsRequired();
        builder.Property(amount => amount.Purpose).HasColumnName("purpose").HasMaxLength(500).IsRequired();

        builder.HasOne<FactCheck>()
            .WithMany()
            .HasForeignKey(amount => amount.CheckId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>
/// Схема источника софинансирования.
/// </summary>
public class FactFundingSourceConfiguration : IEntityTypeConfiguration<FactFundingSource>
{
    /// <summary>
    /// Задаёт таблицу fact_funding_source.
    /// </summary>
    public void Configure(EntityTypeBuilder<FactFundingSource> builder)
    {
        builder.ToTable("fact_funding_source");
        builder.HasKey(source => source.FundingSourceId);
        builder.Property(source => source.FundingSourceId).HasColumnName("funding_source_id").ValueGeneratedOnAdd();
        builder.Property(source => source.CheckId).HasColumnName("check_id");
        builder.Property(source => source.Source).HasColumnName("source").HasMaxLength(300).IsRequired();
        builder.Property(source => source.Share).HasColumnName("share").HasPrecision(9, 4);

        builder.HasOne<FactCheck>()
            .WithMany()
            .HasForeignKey(source => source.CheckId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>
/// Схема адресата.
/// </summary>
public class FactAddresseeConfiguration : IEntityTypeConfiguration<FactAddressee>
{
    /// <summary>
    /// Задаёт таблицу fact_addressee.
    /// </summary>
    public void Configure(EntityTypeBuilder<FactAddressee> builder)
    {
        builder.ToTable("fact_addressee");
        builder.HasKey(addressee => addressee.AddresseeId);
        builder.Property(addressee => addressee.AddresseeId).HasColumnName("addressee_id").ValueGeneratedOnAdd();
        builder.Property(addressee => addressee.CheckId).HasColumnName("check_id");
        builder.Property(addressee => addressee.Name).HasColumnName("name").HasMaxLength(300).IsRequired();
        builder.Property(addressee => addressee.Audience).HasColumnName("audience").HasMaxLength(32).IsRequired();
        builder.Property(addressee => addressee.IsGroup).HasColumnName("is_group");
        builder.HasIndex(addressee => addressee.Audience);

        builder.HasOne<FactCheck>()
            .WithMany()
            .HasForeignKey(addressee => addressee.CheckId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
