namespace FeedbackETL.Infrastructure.Features.Models.CSV
{
    /// <summary>Representa un registro en crudo del archivo CSV de Encuestas de Satisfacción.</summary>
    public record CSVSurveyRow
    {
        /// <summary>Identificador único de opinión.</summary>
        public string OpinionId { get; init; }
        /// <summary>Identificador del cliente (en crudo).</summary>
        public string CustomerId { get; init; }
        /// <summary>Identificador del producto (en crudo).</summary>
        public string ProductId { get; init; }
        /// <summary>Fecha de la encuesta.</summary>
        public DateTime Date { get; init; }
        /// <summary>Texto del comentario de la encuesta.</summary>
        public string Comment { get; init; }
        /// <summary>Etiqueta de sentimiento preclasificada.</summary>
        public string Classification { get; init; }
        /// <summary>Puntaje de satisfacción numérico.</summary>
        public byte SatisfactionScore { get; init; }
        /// <summary>Nombre de la fuente.</summary>
        public string SourceName { get; init; }
    }
}
