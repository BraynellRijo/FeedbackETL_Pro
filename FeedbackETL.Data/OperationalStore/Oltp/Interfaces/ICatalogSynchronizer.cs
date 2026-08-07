namespace FeedbackETL.Data.OperationalStore.Oltp.Interfaces;

/// <summary>Sincroniza las tablas de datos maestros (Products, Customers, Sources) desde archivos CSV hacia la base de datos OLTP antes de ejecutar el pipeline principal.</summary>
public interface ICatalogSynchronizer
{
    /// <summary>Ejecuta la sincronización completa de datos maestros (upsert de productos, clientes, fuentes y registros de respaldo).</summary>
    /// <param name="cancellationToken">Token para cancelar la operación.</param>
    Task SynchronizeMastersAsync(CancellationToken cancellationToken);
}
