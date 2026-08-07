using CsvHelper.Configuration;
using FeedbackETL.Data.Ingestion.Csv.Models;

namespace FeedbackETL.Data.Ingestion.Csv.Mappers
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
