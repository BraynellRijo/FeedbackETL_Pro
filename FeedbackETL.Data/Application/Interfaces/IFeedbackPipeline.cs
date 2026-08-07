using FeedbackETL.Data.Shared.Models.Feedback;

namespace FeedbackETL.Data.Application.Interfaces
{
    /// <summary>Ejecuta el pipeline de transformación de feedback utilizando TPL Dataflow para procesamiento en paralelo.</summary>
    public interface IFeedbackPipelineExecutor
    {
        /// <summary>Procesa un flujo de registros de feedback en crudo a través de bloques de transformación y carga.</summary>
        /// <param name="sourceStream">Flujo asíncrono de registros de feedback en crudo.</param>
        /// <param name="cache">Caché de datos maestros para resolución de identificadores.</param>
        /// <param name="cancellationToken">Token para cancelar el pipeline.</param>
        Task ExecuteAsync(
            IAsyncEnumerable<RawFeedback> sourceStream,
            MasterDataCache cache,
            CancellationToken cancellationToken);
    }
}
