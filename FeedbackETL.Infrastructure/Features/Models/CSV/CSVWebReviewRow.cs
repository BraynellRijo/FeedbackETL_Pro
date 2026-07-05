namespace FeedbackETL.Infrastructure.Features.Models.CSV
{
    /// <summary>Representa un registro en crudo del archivo CSV de Reseñas Web.</summary>
    public record CSVWebReviewRow
    {
        /// <summary>Identificador único de la reseña.</summary>
        public string ReviewId { get; init; }
        /// <summary>Identificador del cliente (en crudo).</summary>
        public string CustomerId { get; init; }
        /// <summary>Identificador del producto (en crudo).</summary>
        public string ProductId { get; init; }
        /// <summary>Fecha de la reseña.</summary>
        public DateTime Date { get; init; }
        /// <summary>Texto de la reseña.</summary>
        public string Comment { get; init; }
        /// <summary>Calificación numérica.</summary>
        public byte Rating { get; init; }
    }
}
