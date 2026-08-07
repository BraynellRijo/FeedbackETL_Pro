using FeedbackETL.Data.OperationalStore.Oltp.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;

namespace FeedbackETL.Data.OperationalStore.Oltp.Persistence.Configurations
{
    /// <summary>Configuración de EF Core para la entidad <see cref="Feedback"/>.</summary>
    public partial class FeedbackConfiguration : IEntityTypeConfiguration<Feedback>
    {
        public void Configure(EntityTypeBuilder<Feedback> entity)
        {
            entity.HasKey(e => e.Id).HasName("PK__Feedback__3214EC07749453A2");

            entity.ToTable("Feedback");

            entity.HasIndex(e => e.OriginalExternalId, "UQ__Feedback__38934FE08743752E").IsUnique();

            entity.Property(e => e.CreatedAtz)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.FeedbackDate).HasColumnType("datetime");
            entity.Property(e => e.OriginalExternalId)
                .IsRequired()
                .HasMaxLength(100);
            entity.Property(e => e.Sentiment).HasMaxLength(50);

            entity.HasOne(d => d.Customer).WithMany(p => p.Feedbacks)
                .HasForeignKey(d => d.CustomerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Feedback__Custom__02FC7413");

            entity.HasOne(d => d.Product).WithMany(p => p.Feedbacks)
                .HasForeignKey(d => d.ProductId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Feedback__Produc__02084FDA");

            entity.HasOne(d => d.Source).WithMany(p => p.Feedbacks)
                .HasForeignKey(d => d.SourceId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Feedback__Source__03F0984C");

            OnConfigurePartial(entity);
        }

        partial void OnConfigurePartial(EntityTypeBuilder<Feedback> entity);
    }
}
