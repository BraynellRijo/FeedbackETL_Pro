using FeedbackETL.Data.Warehouse.Olap.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;

namespace FeedbackETL.Data.Warehouse.Olap.Persistence.Configurations
{
    public partial class FactFeedBackConfiguration : IEntityTypeConfiguration<FactFeedBack>
    {
        public void Configure(EntityTypeBuilder<FactFeedBack> entity)
        {
            entity.HasKey(e => e.FeedBackKey).IsClustered(false);

            entity.Property(e => e.CommentCount).HasDefaultValue(1);
            entity.Property(e => e.CommentId)
                .IsRequired()
                .HasMaxLength(20)
                .IsUnicode(false)
                .HasColumnName("CommentID");
            entity.Property(e => e.EtlloadDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime")
                .HasColumnName("ETLLoadDate");

            entity.HasOne(d => d.CustomerKeyNavigation).WithMany(p => p.FactFeedBacks)
                .HasForeignKey(d => d.CustomerKey)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_FactFeedBacks_DimCustomer");

            entity.HasOne(d => d.DateKeyNavigation).WithMany(p => p.FactFeedBacks)
                .HasForeignKey(d => d.DateKey)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_FactFeedBacks_DimDate");

            entity.HasOne(d => d.ProductKeyNavigation).WithMany(p => p.FactFeedBacks)
                .HasForeignKey(d => d.ProductKey)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_FactFeedBacks_DimProduct");

            entity.HasOne(d => d.SentimentKeyNavigation).WithMany(p => p.FactFeedBacks)
                .HasForeignKey(d => d.SentimentKey)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_FactFeedBacks_DimSentiment");

            entity.HasOne(d => d.SourceKeyNavigation).WithMany(p => p.FactFeedBacks)
                .HasForeignKey(d => d.SourceKey)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_FactFeedBacks_DimSource");

            OnConfigurePartial(entity);
        }

        partial void OnConfigurePartial(EntityTypeBuilder<FactFeedBack> entity);
    }
}
