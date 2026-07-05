using CsvHelper.Configuration;
using FeedbackETL.Infrastructure.Features.Models.CSV;

namespace FeedbackETL.Infrastructure.Features.Feedbacks.Mapping.FeedbackMaps
{
    /// <summary>Mapea las columnas del CSV de Comentarios Sociales (<c>IdComment</c>, <c>IdCliente</c>, <c>IdProducto</c>, <c>Fuente</c>, <c>Fecha</c>, <c>Comentario</c>) a las propiedades de <see cref="CSVSocialCommentRow"/>.</summary>
    public class SocialCommentMap : ClassMap<CSVSocialCommentRow>
    {
        public SocialCommentMap()
        {
            Map(m => m.CommentId).Name("IdComment");
            Map(m => m.CustomerId).Name("IdCliente");
            Map(m => m.ProductId).Name("IdProducto");
            Map(m => m.SourceName).Name("Fuente");
            Map(m => m.Date).Name("Fecha");
            Map(m => m.Comment).Name("Comentario");
        }
    }
}
