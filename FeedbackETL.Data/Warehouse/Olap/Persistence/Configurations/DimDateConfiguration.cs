using FeedbackETL.Data.Warehouse.Olap.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;

namespace FeedbackETL.Data.Warehouse.Olap.Persistence.Configurations
{
    public partial class DimDateConfiguration : IEntityTypeConfiguration<DimDate>
    {
        public void Configure(EntityTypeBuilder<DimDate> entity)
        {
            entity.HasKey(e => e.DateKey).HasName("PK__DimDate__40DF45E3302EC5C6");

            entity.ToTable("DimDate");

            entity.Property(e => e.DateKey).ValueGeneratedNever();
            entity.Property(e => e.MonthName)
                .IsRequired()
                .HasMaxLength(20)
                .IsUnicode(false);
            entity.Property(e => e.WeekDayName)
                .IsRequired()
                .HasMaxLength(15)
                .IsUnicode(false);
            entity.Property(e => e.YearQuarter)
                .IsRequired()
                .HasMaxLength(7)
                .IsUnicode(false);

            OnConfigurePartial(entity);
        }

        partial void OnConfigurePartial(EntityTypeBuilder<DimDate> entity);
    }
}
