using FeedbackETL.Data.OperationalStore.Oltp.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FeedbackETL.Data.OperationalStore.Oltp.Persistence.Configurations
{
    /// <summary>Configuración de EF Core para la entidad <see cref="SourceType"/>.</summary>
    public partial class SourceTypeConfiguration : IEntityTypeConfiguration<SourceType>
    {
        public void Configure(EntityTypeBuilder<SourceType> entity)
        {
            entity.HasKey(e => e.Id).HasName("PK__SourceTy__3214EC0706407DFC");

            entity.HasIndex(e => e.Name, "UQ__SourceTy__737584F690FC9676").IsUnique();

            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(100);

            OnConfigurePartial(entity);
        }

        partial void OnConfigurePartial(EntityTypeBuilder<SourceType> entity);
    }
}
