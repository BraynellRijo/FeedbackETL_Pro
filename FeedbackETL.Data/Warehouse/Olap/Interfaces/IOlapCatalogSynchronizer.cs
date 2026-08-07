using FeedbackETL.Data.Warehouse.Olap.Models;

namespace FeedbackETL.Data.Warehouse.Olap.Interfaces
{
    /// <summary>Sincroniza los datos maestros de la base OLTP hacia las dimensiones conformadas del almacén OLAP.</summary>
    public interface IOlapCatalogSynchronizer
    {
        /// <summary>Ejecuta la sincronización completa de las dimensiones OLAP desde los datos maestros de origen.</summary>
        /// <param name="cancellationToken">Token para cancelar la operación.</param>
        Task<DimensionSyncResult> SyncDimensionsAsync(
            FeedbackDateRange dateRange,
            CancellationToken cancellationToken);
    }
}
