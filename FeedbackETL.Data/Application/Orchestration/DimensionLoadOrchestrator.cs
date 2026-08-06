using FeedbackETL.Data.Application.Contracts;
using FeedbackETL.Data.Ingestion.Csv.Contracts;
using FeedbackETL.Data.OperationalStore.Oltp.Contracts;
using FeedbackETL.Data.Shared.Contracts.Services;
using FeedbackETL.Data.Warehouse.Olap.Contracts;
using Microsoft.Extensions.Logging;

namespace FeedbackETL.Data.Application.Orchestration;

/// <summary>Ejecuta exclusivamente la preparación OLTP, dimensiones OLAP y caché de claves.</summary>
public sealed class DimensionLoadOrchestrator(
    ICatalogSynchronizer catalogSynchronizer,
    IFeedbackDateRangeProvider dateRangeProvider,
    IOlapCatalogSynchronizer olapCatalogSynchronizer,
    IDimensionKeyCacheProvider cacheProvider,
    IMetricsCollector metrics,
    ILogger<DimensionLoadOrchestrator> logger) : IDimensionLoadOrchestrator
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        using var duration = metrics.MeasurePipelineDuration();
        try
        {
            logger.LogInformation("Iniciando fase exclusiva de dimensiones.");
            await catalogSynchronizer.SynchronizeMastersAsync(cancellationToken);
            var range = await dateRangeProvider.GetRangeAsync(cancellationToken);
            var result = await olapCatalogSynchronizer.SyncDimensionsAsync(range, cancellationToken);
            var cache = await cacheProvider.RefreshAsync(cancellationToken);

            logger.LogInformation(
                "Fase dimensional completada en {Seconds:F2}s. Caché: {Products} productos, {Customers} clientes, {Sources} fuentes, {Dates} fechas.",
                result.Duration.TotalSeconds,
                cache.Products.Count,
                cache.Customers.Count,
                cache.Sources.Count,
                cache.Dates.Count);
        }
        catch
        {
            metrics.RecordError("dimensions.sync_failure");
            throw;
        }
    }
}
