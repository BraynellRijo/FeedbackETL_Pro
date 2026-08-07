namespace FeedbackETL.Data.Shared.Models.Feedback
{
    /// <summary>Registro de feedback después de la normalización y resolución de datos maestros, listo para cargar en la base de datos OLTP.</summary>
    public class ProcessedFeedback
    {
        /// <summary>Identificador único del sistema de origen (usado para desduplicación).</summary>
        public string OriginalExternalId { get; init; }
        /// <summary>Identificador de producto resuelto desde el catálogo maestro.</summary>
        public int ProductId { get; init; }
        /// <summary>Identificador de cliente resuelto desde el catálogo maestro.</summary>
        public int CustomerId { get; init; }
        /// <summary>Identificador de fuente resuelto.</summary>
        public int SourceId { get; init; }
        /// <summary>Fecha del feedback ya parseada.</summary>
        public DateTime FeedbackDate { get; init; }
        /// <summary>Texto del comentario del feedback.</summary>
        public string Comment { get; init; }
        /// <summary>Calificación numérica opcional.</summary>
        public byte? Rating { get; init; }
        /// <summary>Clasificación de sentimiento.</summary>
        public string Sentiment { get; init; }
    }
}
