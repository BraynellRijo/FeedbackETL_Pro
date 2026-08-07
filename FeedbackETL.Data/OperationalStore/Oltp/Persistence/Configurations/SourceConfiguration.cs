using FeedbackETL.Data.OperationalStore.Oltp.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;

namespace FeedbackETL.Data.OperationalStore.Oltp.Persistence.Configurations
{
    /// <summary>Configuración de EF Core para la entidad <see cref="Source"/>.</summary>
    public partial class SourceConfiguration : IEntityTypeConfiguration<Source>
    {
        public void Configure(EntityTypeBuilder<Source> entity)
        {
            entity.HasKey(e => e.Id).HasName("PK__Sources__3214EC076F526C64");

            entity.Property(e => e.UploadAt).HasColumnType("datetime");

            entity.HasOne(d => d.SourceType).WithMany(p => p.Sources)
                .HasForeignKey(d => d.SourceTypeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Sources__SourceT__7E37BEF6");

            OnConfigurePartial(entity);
        }

        partial void OnConfigurePartial(EntityTypeBuilder<Source> entity);
    }
}
