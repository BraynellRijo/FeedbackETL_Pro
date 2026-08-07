using FeedbackETL.Data.Application.Interfaces;
using FeedbackETL.Data.Ingestion.Csv.Interfaces;
using FeedbackETL.Data.OperationalStore.Oltp.Interfaces;
using FeedbackETL.Data.Shared.Interfaces.Services;
using FeedbackETL.Data.Shared.Models.Feedback;
using FeedbackETL.Data.Warehouse.Olap.Interfaces;
using Microsoft.Extensions.Logging;

namespace FeedbackETL.Data.Application.Orchestration;

/// <summary>Ejecuta secuencialmente OLTP y, cuando termina, las dimensiones OLAP.</summary>
public sealed class PipelineOrchestrator(
    ICatalogSynchronizer catalogSynchronizer,
    IMasterDataCacheService masterDataCacheService,
    IDataExtractor<RawFeedback> feedbackExtractor,
    IFeedbackPipelineExecutor feedbackPipeline,
    IFeedbackDateRangeProvider dateRangeProvider,
    IOlapCatalogSynchronizer olapCatalogSynchronizer,
    IMetricsCollector metrics,
    ILogger<PipelineOrchestrator> logger) : IPipelineOrchestrator
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        using var duration = metrics.MeasurePipelineDuration();
        try
        {
            logger.LogInformation("Iniciando ETL lineal.");
            await catalogSynchronizer.SynchronizeMastersAsync(cancellationToken);
            logger.LogInformation("Fase 1/3 completada: catálogos OLTP.");

            var cache = await masterDataCacheService.LoadCacheAsync(cancellationToken);
            await feedbackPipeline.ExecuteAsync(
                feedbackExtractor.ExtractAsync(cancellationToken), cache, cancellationToken);
            logger.LogInformation("Fase 2/3 completada: feedback OLTP.");

            var range = await dateRangeProvider.GetRangeAsync(cancellationToken);
            var result = await olapCatalogSynchronizer.SyncDimensionsAsync(range, cancellationToken);
            logger.LogInformation(
                "Fase 3/3 completada: dimensiones OLAP en {Seconds:F2}s; {Rows} filas preparadas.",
                result.Duration.TotalSeconds, result.TotalStaged);
        }
        catch
        {
            metrics.RecordError("etl.failure");
            throw;
        }
    }
}
