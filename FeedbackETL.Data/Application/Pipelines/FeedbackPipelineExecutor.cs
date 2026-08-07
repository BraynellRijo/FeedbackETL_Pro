using FeedbackETL.Data.Shared.Models.Feedback;
using Microsoft.Extensions.Options;
using System.Threading.Tasks.Dataflow;
using FeedbackETL.Data.Application.Interfaces;
using FeedbackETL.Data.OperationalStore.Oltp.Interfaces;
using FeedbackETL.Data.Shared.Interfaces.Services;
using FeedbackETL.Data.Shared.Interfaces.Helpers;

namespace FeedbackETL.Data.Application.Pipelines
{
    /// <summary>Orquesta el pipeline de Dataflow: construye los bloques de transformación y acción, los enlaza y alimenta el flujo de origen, bifurcando la carga hacia OLTP y OLAP.</summary>
    public class FeedbackPipelineExecutor(
        ILoader loaderService,
        IIdNormalizationHelper idNormalizationHelper,
        IMetricsCollector metrics,
        IOptions<FeedbackOptions> options) : IFeedbackPipelineExecutor
    {
        /// <inheritdoc />
        public async Task ExecuteAsync(IAsyncEnumerable<RawFeedback> sourceStream, MasterDataCache cache, CancellationToken cancellationToken)
        {
            var pipelineBuilder = new OLTPPipelineBuilder(loaderService, cache, idNormalizationHelper, metrics, options);

            var transformBlock = pipelineBuilder.BuildTransformForOLTPBlock();
            var batchBlock = pipelineBuilder.BuildBatchBlock(cancellationToken);
            var loadBlock = pipelineBuilder.BuildBatchLoadBlock(cancellationToken);

            transformBlock.LinkTo(batchBlock, new DataflowLinkOptions { PropagateCompletion = true });
            batchBlock.LinkTo(loadBlock, new DataflowLinkOptions { PropagateCompletion = true });

            await foreach (var rawFeedback in sourceStream.WithCancellation(cancellationToken))
            {
                if (!await transformBlock.SendAsync(rawFeedback, cancellationToken))
                    throw new InvalidOperationException("El pipeline OLTP dejó de aceptar registros.");
            }

            transformBlock.Complete();
            await loadBlock.Completion;
        }
    }
}
