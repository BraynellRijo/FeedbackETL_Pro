using CsvHelper.Configuration;
using FeedbackETL.Infrastructure.Features.Models.CSV;

namespace FeedbackETL.Infrastructure.Features.Feedbacks.Mapping.FeedbackMaps
{
    /// <summary>Mapea las columnas del CSV de Productos (<c>IdProducto</c>, <c>Nombre</c>, <c>Categoría</c>) a las propiedades de <see cref="CSVProductRow"/>.</summary>
    public sealed class ProductMap : ClassMap<CSVProductRow>
    {
        public ProductMap()
        {
            Map(m => m.Id).Name("IdProducto");
            Map(m => m.Name).Name("Nombre");
            Map(m => m.CategoryName).Name("Categoría");
        }
    }
}
