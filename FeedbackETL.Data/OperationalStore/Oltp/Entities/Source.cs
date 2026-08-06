namespace FeedbackETL.Data.OperationalStore.Oltp.Entities;

/// <summary>Representa una fuente de datos (carga de archivo) desde la cual se extrajo feedback.</summary>
public class Source
{
    /// <summary>Clave primaria.</summary>
    public int Id { get; set; }

    /// <summary>Clave foránea hacia SourceType.</summary>
    public int SourceTypeId { get; set; }

    /// <summary>Fecha en que se cargó el archivo de origen.</summary>
    public DateTime UploadAt { get; set; }

    /// <summary>Propiedad de navegación.</summary>
    public ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();

    /// <summary>Propiedad de navegación.</summary>
    public SourceType SourceType { get; set; }
}