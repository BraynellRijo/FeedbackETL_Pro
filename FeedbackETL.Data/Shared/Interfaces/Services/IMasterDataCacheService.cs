using FeedbackETL.Data.Shared.Models.Feedback;

namespace FeedbackETL.Data.Shared.Interfaces.Services
{
    /// <summary>Carga los diccionarios de datos maestros (productos, clientes, fuentes) en memoria para el paso de transformación.</summary>
    public interface IMasterDataCacheService
    {
        /// <summary>Consulta la base de datos OLTP y retorna un <see cref="MasterDataCache"/> con todos los registros maestros actuales.</summary>
        /// <param name="cancellationToken">Token para cancelar la operación.</param>
        Task<MasterDataCache> LoadCacheAsync(CancellationToken cancellationToken);
    }
}
