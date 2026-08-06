using FeedbackETL.Data.Warehouse.Olap.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;

namespace FeedbackETL.Data.Warehouse.Olap.Persistence.Configurations
{
    public partial class DimSourceConfiguration : IEntityTypeConfiguration<DimSource>
    {
        public void Configure(EntityTypeBuilder<DimSource> entity)
        {
            entity.HasKey(e => e.SourceKey).HasName("PK__DimSourc__F0C8A67E1334CC4F");

            entity.ToTable("DimSource");

            entity.HasIndex(e => new { e.Channel, e.SubChannel, e.FileName }, "UQ_DimSource_Natural").IsUnique();

            entity.HasIndex(e => e.SourceId, "UX_DimSource_SourceID")
                .IsUnique()
                .HasFilter("[SourceID] IS NOT NULL");

            entity.Property(e => e.SourceId).HasColumnName("SourceID");

            entity.Property(e => e.Channel)
                .IsRequired()
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.FileName)
                .IsRequired()
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.SourceType)
                .IsRequired()
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.SubChannel)
                .HasMaxLength(30)
                .IsUnicode(false);

            OnConfigurePartial(entity);
        }

        partial void OnConfigurePartial(EntityTypeBuilder<DimSource> entity);
    }
}
