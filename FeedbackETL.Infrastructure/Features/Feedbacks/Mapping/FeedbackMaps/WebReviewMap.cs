using CsvHelper.Configuration;
using FeedbackETL.Infrastructure.Features.Models.CSV;

namespace FeedbackETL.Infrastructure.Features.Feedbacks.Mapping.FeedbackMaps
{
    /// <summary>Mapea las columnas del CSV de Reseñas Web (<c>IdReview</c>, <c>IdCliente</c>, <c>IdProducto</c>, <c>Fecha</c>, <c>Comentario</c>, <c>Rating</c>) a las propiedades de <see cref="CSVWebReviewRow"/>.</summary>
    public class WebReviewMap : ClassMap<CSVWebReviewRow>
    {
        public WebReviewMap()
        {
            Map(m => m.ReviewId).Name("IdReview");
            Map(m => m.CustomerId).Name("IdCliente");
            Map(m => m.ProductId).Name("IdProducto");
            Map(m => m.Date).Name("Fecha");
            Map(m => m.Comment).Name("Comentario");
            Map(m => m.Rating).Name("Rating");
        }
    }
}
