namespace FeedbackETL.Data.OperationalStore.Oltp.Entities;

/// <summary>Representa una clasificación de fuentes de datos (ej. CSV, Web, Red Social).</summary>
public class SourceType
{
    /// <summary>Clave primaria.</summary>
    public int Id { get; set; }

    /// <summary>Nombre único del tipo de fuente.</summary>
    public string Name { get; set; }

    /// <summary>Propiedad de navegación.</summary>
    public ICollection<Source> Sources { get; set; } = new List<Source>();
}