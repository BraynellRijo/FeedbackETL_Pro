namespace FeedbackETL.Data.OperationalStore.Oltp.Entities;

/// <summary>Representa una categoría de producto dentro del dominio del catálogo.</summary>
public class Category
{
    /// <summary>Clave primaria.</summary>
    public int Id { get; set; }

    /// <summary>Nombre único de la categoría.</summary>
    public string Name { get; set; }

    /// <summary>Propiedad de navegación: productos que pertenecen a esta categoría.</summary>
    public ICollection<Product> Products { get; set; } = new List<Product>();
}