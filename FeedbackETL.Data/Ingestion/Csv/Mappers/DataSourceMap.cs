using CsvHelper.Configuration;
using FeedbackETL.Data.Ingestion.Csv.Models;

namespace FeedbackETL.Data.Ingestion.Csv.Mappers
{
    /// <summary>Mapea las columnas del CSV de Fuentes de Datos (<c>IdFuente</c>, <c>TipoFuente</c>, <c>FechaCarga</c>) a las propiedades de <see cref="CSVDataSourceRow"/>.</summary>
    public sealed class DataSourceMap : ClassMap<CSVDataSourceRow>
    {
        public DataSourceMap()
        {
            Map(m => m.Id).Name("IdFuente");
            Map(m => m.SourceType).Name("TipoFuente");
            Map(m => m.LoadDate).Name("FechaCarga");
        }
    }
}
