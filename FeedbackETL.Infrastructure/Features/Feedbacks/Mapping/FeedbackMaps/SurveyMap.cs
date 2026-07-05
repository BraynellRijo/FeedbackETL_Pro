
using CsvHelper.Configuration;
using FeedbackETL.Infrastructure.Features.Models.CSV;

namespace FeedbackETL.Infrastructure.Features.Feedbacks.Mapping.FeedbackMaps
{
    /// <summary>Mapea las columnas del CSV de Encuestas (<c>IdOpinion</c>, <c>IdCliente</c>, <c>IdProducto</c>, <c>Fecha</c>, <c>Comentario</c>, <c>Clasificación</c>, <c>PuntajeSatisfacción</c>, <c>Fuente</c>) a las propiedades de <see cref="CSVSurveyRow"/>.</summary>
    public class SurveyMap : ClassMap<CSVSurveyRow>
    {
        public SurveyMap()
        {
            Map(m => m.OpinionId).Name("IdOpinion");
            Map(m => m.CustomerId).Name("IdCliente");
            Map(m => m.ProductId).Name("IdProducto");
            Map(m => m.Date).Name("Fecha");
            Map(m => m.Comment).Name("Comentario");
            Map(m => m.Classification).Name("Clasificación");
            Map(m => m.SatisfactionScore).Name("PuntajeSatisfacción");
            Map(m => m.SourceName).Name("Fuente");
        }
    }
}
