namespace FeedbackETL.Application.Interfaces
{
    /// <summary>Orquesta el pipeline ETL completo: sincronización maestra, caché, extracción, transformación y carga.</summary>
    public interface IFeedbackETLOrchestrator
    {
        /// <summary>Ejecuta el pipeline ETL completo sincronizando datos maestros, extrayendo feedback, transformándolo y cargándolo.</summary>
        /// <param name="cancellationToken">Token para cancelar el pipeline.</param>
        Task RunPipelineAsync(CancellationToken cancellationToken);
    }
}
