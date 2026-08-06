using CsvHelper.Configuration;
using FeedbackETL.Data.Ingestion.Csv.Models;

namespace FeedbackETL.Data.Ingestion.Csv.Mappers
{
    /// <summary>Mapea las columnas del CSV de Clientes (<c>IdCliente</c>, <c>Nombre</c>, <c>Email</c>) a las propiedades de <see cref="CSVCustomerRow"/>.</summary>
    public sealed class CustomerMap : ClassMap<CSVCustomerRow>
    {
        public CustomerMap()
        {
            Map(m => m.Id).Name("IdCliente");
            Map(m => m.Name).Name("Nombre");
            Map(m => m.Email).Name("Email");
        }
    }
}
