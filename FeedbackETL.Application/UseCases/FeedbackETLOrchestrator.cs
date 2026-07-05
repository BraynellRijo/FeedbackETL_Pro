using FeedbackETL.Application.Interfaces;
using FeedbackETL.Core.Interfaces.Services;
using FeedbackETL.Core.Interfaces.Services.Extractors;
using FeedbackETL.Core.Interfaces.Services.Loaders;
using FeedbackETL.Core.Models.Feedback;
using Microsoft.Extensions.Logging;

namespace FeedbackETL.Application.UseCases
{
    /// <summary>Coordina el pipeline ETL de cuatro fases: sincronizar datos maestros, cachearlos, extraer feedback en crudo y ejecutar el pipeline de transformación-carga.</summary>
    public class FeedbackETLOrchestrator(
        ICatalogSynchronizer catalogSynchronizer,
        IMasterDataCacheService cacheService,
        IDataExtractor<RawFeedback> extractor,
        IFeedbackLoader loaderService,
        IFeedbackPipelineExecutor pipelineExecutor,
        IMetricsCollector metrics,
        ILogger<FeedbackETLOrchestrator> logger) : IFeedbackETLOrchestrator
    {
        public async Task RunPipelineAsync(CancellationToken cancellationToken)
        {
            using var durationTracker = metrics.MeasurePipelineDuration();

            try
            {
                logger.LogInformation("Primera etapa: Sincronizando datos maestros.");
                await catalogSynchronizer.SynchronizeMastersAsync(cancellationToken);

                logger.LogInformation("Segunda etapa: Caché de datos maestros.");
                var cachedMasters = await cacheService.LoadCacheAsync(cancellationToken);
                logger.LogInformation("Datos maestros almacenados en caché con éxito.");

                logger.LogInformation("Tercera etapa: Extrayendo feedback en crudo.");
                var rawFeedbackStream = extractor.ExtractAsync(cancellationToken);

                logger.LogInformation("Cuarta etapa: Ejecutando el pipeline de feedback.");
                await pipelineExecutor.ExecuteAsync(rawFeedbackStream, cachedMasters, cancellationToken);

                logger.LogInformation("Pipeline ETL finalizado con éxito.");
            }
            catch (Exception ex)
            {
                metrics.RecordError("orchestrator.pipeline_failure");
                logger.LogError(ex, "Pipeline ETL failed.");
                throw;
            }
        }
    }
}
