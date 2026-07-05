namespace FeedbackETL.Infrastructure.Features.Models.CSV;

/// <summary>Representa una fila del archivo CSV de Fuentes de Datos.</summary>
public record CSVDataSourceRow
{
    /// <summary>Identificador de la fuente (puede contener prefijo no numérico).</summary>
    public string Id { get; init; }
    /// <summary>Etiqueta del tipo de fuente (ej. "Red Social", "CSV").</summary>
    public string SourceType { get; init; }
    /// <summary>Fecha en que se cargó la fuente.</summary>
    public DateTime LoadDate { get; init; }
}
