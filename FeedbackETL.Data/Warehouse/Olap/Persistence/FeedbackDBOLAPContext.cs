using FeedbackETL.Data.Warehouse.Olap.Entities;
using Microsoft.EntityFrameworkCore;

namespace FeedbackETL.Data.Warehouse.Olap.Persistence;

public partial class FeedbackDBOLAPContext : DbContext
{
    public FeedbackDBOLAPContext(DbContextOptions<FeedbackDBOLAPContext> options)
        : base(options)
    {
    }

    public virtual DbSet<DimCustomer> DimCustomers { get; set; }

    public virtual DbSet<DimDate> DimDates { get; set; }

    public virtual DbSet<DimProduct> DimProducts { get; set; }

    public virtual DbSet<DimSentiment> DimSentiments { get; set; }

    public virtual DbSet<DimSource> DimSources { get; set; }

    public virtual DbSet<FactFeedBack> FactFeedBacks { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new Configurations.DimCustomerConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.DimDateConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.DimProductConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.DimSentimentConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.DimSourceConfiguration());
        modelBuilder.ApplyConfiguration(new Configurations.FactFeedBackConfiguration());

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
