namespace FeedbackETL.Data.Shared.Models.Feedback
{
    /// <summary>Registro de feedback sin procesar, extraído directamente del archivo fuente antes de la transformación y validación.</summary>
    public class RawFeedback
    {
        /// <summary>Identificador único del sistema de origen.</summary>
        public string OriginalExternalId { get; set; }
        /// <summary>Etiqueta que identifica el tipo de fuente (ej. "Red Social", "CSV", "Web").</summary>
        public string SourceType { get; set; }
        /// <summary>Identificador de cliente en crudo tal como aparece en el origen.</summary>
        public string RawCustomerId { get; set; }
        /// <summary>Identificador de producto en crudo tal como aparece en el origen.</summary>
        public string RawProductId { get; set; }
        /// <summary>Fecha en crudo tal como aparece en el origen.</summary>
        public string RawDate { get; set; }
        /// <summary>Texto del comentario del feedback.</summary>
        public string Comment { get; set; }
        /// <summary>Valor de calificación en crudo opcional.</summary>
        public string? RawRating { get; set; }
        /// <summary>Valor de sentimiento en crudo opcional proveniente del origen.</summary>
        public string? RawSentiment { get; set; }
    }
}
