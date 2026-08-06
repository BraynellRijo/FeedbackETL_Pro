using FeedbackETL.Data.Warehouse.Olap.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace FeedbackETL.Data.Warehouse.Olap.Persistence.Configurations
{
    public partial class DimCustomerConfiguration : IEntityTypeConfiguration<DimCustomer>
    {
        public void Configure(EntityTypeBuilder<DimCustomer> entity)
        {
            entity.HasKey(e => e.CustomerKey).HasName("PK__DimCusto__95011E64DB67A72D");

            entity.ToTable("DimCustomer");

            entity.HasIndex(e => e.CustomerId, "UX_DimCustomer_Active")
                .IsUnique()
                .HasFilter("[IsActive] = 1");

            entity.Property(e => e.Country)
                .HasMaxLength(50)
                .IsUnicode(false);
            entity.Property(e => e.CustomerId).HasColumnName("CustomerID");
            entity.Property(e => e.CustomerType)
                .HasMaxLength(30)
                .IsUnicode(false);
            entity.Property(e => e.Email)
                .IsRequired()
                .HasMaxLength(200)
                .IsUnicode(false);
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.Segment)
                .HasMaxLength(50)
                .IsUnicode(false);

            OnConfigurePartial(entity);
        }

        partial void OnConfigurePartial(EntityTypeBuilder<DimCustomer> entity);
    }
}
