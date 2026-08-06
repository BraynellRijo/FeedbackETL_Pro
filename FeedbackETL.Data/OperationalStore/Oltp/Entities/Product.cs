namespace FeedbackETL.Data.OperationalStore.Oltp.Entities;

/// <summary>Representa un producto en el catálogo.</summary>
public class Product
{
    /// <summary>Clave primaria.</summary>
    public int Id { get; set; }

    /// <summary>Clave foránea hacia Category.</summary>
    public int CategoryId { get; set; }

    /// <summary>Nombre del producto.</summary>
    public string Name { get; set; }

    /// <summary>Propiedad de navegación.</summary>
    public Category Category { get; set; }

    /// <summary>Propiedad de navegación: feedbacks relacionados con este producto.</summary>
    public ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();
}