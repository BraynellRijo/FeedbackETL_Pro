using FeedbackETL.Data.Warehouse.Olap.Entities;

namespace FeedbackETL.Data.Warehouse.Olap.Interfaces
{
    /// <summary>Carga los registros transformados en la tabla de hechos OLAP (FactFeedBacks).</summary>
    public interface IFactFeedbackLoader
    {
        /// <summary>Inserta un lote de hechos en la tabla de hechos del almacén de datos OLAP mediante BulkCopy.</summary>
        /// <param name="facts">Lote de registros de hechos a cargar.</param>
        /// <param name="cancellationToken">Token para cancelar la operación.</param>
        Task LoadBatchAsync(IEnumerable<FactFeedBack> facts, CancellationToken cancellationToken);
    }
}
