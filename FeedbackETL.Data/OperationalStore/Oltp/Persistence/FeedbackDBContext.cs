using FeedbackETL.Data.OperationalStore.Oltp.Entities;
using FeedbackETL.Data.OperationalStore.Oltp.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace FeedbackETL.Data.OperationalStore.Oltp.Persistence;

/// <summary>Contexto de base de datos de Entity Framework Core para la base de datos OLTP de Feedback.</summary>
public partial class FeedbackDBContext : DbContext
{
    /// <summary>Crea un nuevo contexto con las opciones dadas.</summary>
    public FeedbackDBContext(DbContextOptions<FeedbackDBContext> options)
        : base(options)
    {
    }

    /// <summary>Tabla de categorías.</summary>
    public virtual DbSet<Category> Categories { get; set; }

    /// <summary>Tabla de clientes.</summary>
    public virtual DbSet<Customer> Customers { get; set; }

    /// <summary>Tabla de feedback.</summary>
    public virtual DbSet<Feedback> Feedbacks { get; set; }

    /// <summary>Tabla de productos.</summary>
    public virtual DbSet<Product> Products { get; set; }

    /// <summary>Tabla de fuentes.</summary>
    public virtual DbSet<Source> Sources { get; set; }

    /// <summary>Tabla de tipos de fuente.</summary>
    public virtual DbSet<SourceType> SourceTypes { get; set; }

    /// <summary>Aplica las configuraciones de entidad para todas las entidades del dominio.</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new CategoryConfiguration());
        modelBuilder.ApplyConfiguration(new CustomerConfiguration());
        modelBuilder.ApplyConfiguration(new FeedbackConfiguration());
        modelBuilder.ApplyConfiguration(new ProductConfiguration());
        modelBuilder.ApplyConfiguration(new SourceConfiguration());
        modelBuilder.ApplyConfiguration(new SourceTypeConfiguration());

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
