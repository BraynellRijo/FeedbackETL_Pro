namespace FeedbackETL.Data.OperationalStore.Oltp.Entities;

/// <summary>Representa un registro de feedback procesado almacenado en la base de datos OLTP.</summary>
public class Feedback
{
    /// <summary>Clave primaria.</summary>
    public int Id { get; set; }

    /// <summary>Identificador único del sistema de origen para desduplicación.</summary>
    public string OriginalExternalId { get; set; }

    /// <summary>Clave foránea hacia Product.</summary>
    public int ProductId { get; set; }

    /// <summary>Clave foránea hacia Customer.</summary>
    public int CustomerId { get; set; }

    /// <summary>Clave foránea hacia Source.</summary>
    public int SourceId { get; set; }

    /// <summary>Fecha en que el feedback fue originalmente enviado.</summary>
    public DateTime FeedbackDate { get; set; }

    /// <summary>Contenido textual del feedback.</summary>
    public string Comment { get; set; }

    /// <summary>Calificación numérica opcional (1-10).</summary>
    public byte? Rating { get; set; }

    /// <summary>Clasificación de sentimiento opcional.</summary>
    public string Sentiment { get; set; }

    /// <summary>Marca de tiempo de creación del registro en base de datos.</summary>
    public DateTime? CreatedAtz { get; set; }

    /// <summary>Propiedad de navegación.</summary>
    public Customer Customer { get; set; }

    /// <summary>Propiedad de navegación.</summary>
    public Product Product { get; set; }

    /// <summary>Propiedad de navegación.</summary>
    public Source Source { get; set; }
}