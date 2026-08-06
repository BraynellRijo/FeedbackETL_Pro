using FeedbackETL.Data.Warehouse.Olap.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;

namespace FeedbackETL.Data.Warehouse.Olap.Persistence.Configurations
{
    public partial class DimSentimentConfiguration : IEntityTypeConfiguration<DimSentiment>
    {
        public void Configure(EntityTypeBuilder<DimSentiment> entity)
        {
            entity.HasKey(e => e.SentimentKey).HasName("PK__DimSenti__A3037E7C2C546FC0");

            entity.ToTable("DimSentiment");

            entity.HasIndex(e => e.Sentiment, "UQ__DimSenti__FE47ED29BFB03450").IsUnique();

            entity.Property(e => e.Description)
                .IsRequired()
                .HasMaxLength(100)
                .IsUnicode(false);
            entity.Property(e => e.Sentiment)
                .IsRequired()
                .HasMaxLength(15)
                .IsUnicode(false);

            OnConfigurePartial(entity);
        }

        partial void OnConfigurePartial(EntityTypeBuilder<DimSentiment> entity);
    }
}
