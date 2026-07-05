namespace FeedbackETL.Infrastructure.Features.Models.CSV
{
    /// <summary>Representa un registro en crudo del archivo CSV de comentarios de Redes Sociales.</summary>
    public record CSVSocialCommentRow
    {
        /// <summary>Identificador único del comentario.</summary>
        public string CommentId { get; init; }
        /// <summary>Identificador del cliente (en crudo).</summary>
        public string CustomerId { get; init; }
        /// <summary>Identificador del producto (en crudo).</summary>
        public string ProductId { get; init; }
        /// <summary>Nombre de la fuente.</summary>
        public string SourceName { get; init; }
        /// <summary>Fecha del comentario.</summary>
        public DateTime Date { get; init; }
        /// <summary>Texto del comentario.</summary>
        public string Comment { get; init; }
    }
}
