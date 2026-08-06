using FeedbackETL.Data.Warehouse.Olap.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;

namespace FeedbackETL.Data.Warehouse.Olap.Persistence.Configurations
{
    public partial class DimProductConfiguration : IEntityTypeConfiguration<DimProduct>
    {
        public void Configure(EntityTypeBuilder<DimProduct> entity)
        {
            entity.HasKey(e => e.ProductKey).HasName("PK__DimProdu__A15E99B3656DCD43");

            entity.ToTable("DimProduct");

            entity.HasIndex(e => e.ProductId, "UQ__DimProdu__B40CC6EC546F5413").IsUnique();

            entity.Property(e => e.Category)
                .IsRequired()
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.LoadDate)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.ProductId).HasColumnName("ProductID");

            OnConfigurePartial(entity);
        }

        partial void OnConfigurePartial(EntityTypeBuilder<DimProduct> entity);
    }
}
