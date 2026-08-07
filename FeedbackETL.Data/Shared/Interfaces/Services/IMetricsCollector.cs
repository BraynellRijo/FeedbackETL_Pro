namespace FeedbackETL.Data.Shared.Interfaces.Services;

/// <summary>Recolecta métricas de la aplicación para observabilidad (contadores e histogramas) expuestas mediante System.Diagnostics.Metrics.</summary>
public interface IMetricsCollector
{
    /// <summary>Registra que un número de registros de feedback en crudo fueron extraídos de una fuente determinada.</summary>
    /// <param name="sourceType">Nombre lógico de la fuente (ej. "Social_Comments", "Surveys").</param>
    /// <param name="count">Cantidad de registros extraídos.</param>
    void RecordExtracted(string sourceType, int count = 1);

    /// <summary>Registra que un registro de feedback fue transformado exitosamente.</summary>
    void RecordProcessed(int count = 1);

    /// <summary>Registra que un registro de feedback fue cargado exitosamente en la base de datos.</summary>
    void RecordLoaded(int count = 1);

    /// <summary>Registra un error del pipeline para el paso especificado.</summary>
    /// <param name="step">Etiqueta que identifica dónde ocurrió el error (ej. "extraction.duplicate").</param>
    void RecordError(string step);

    /// <summary>Inicia la medición de la duración completa del pipeline. Al disponer el handle retornado se registra el tiempo transcurrido.</summary>
    IDisposable MeasurePipelineDuration();
}
