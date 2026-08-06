using FeedbackETL.Data.Application.Contracts;
using FeedbackETL.Data.Shared.Contracts.Helpers;
using FeedbackETL.Data.Shared.Contracts.Services;
using FeedbackETL.Data.OperationalStore.Oltp.Contracts;
using FeedbackETL.Data.Warehouse.Olap.Contracts;
using FeedbackETL.Data.Shared.Models.Feedback;
using Microsoft.Extensions.Options;
using System.Threading.Tasks.Dataflow;

namespace FeedbackETL.Data.Application.Pipelines
{
    /// <summary>Orquesta el pipeline de Dataflow: construye los bloques de transformación y acción, los enlaza y alimenta el flujo de origen, bifurcando la carga hacia OLTP y OLAP.</summary>
    public class FeedbackPipelineExecutor(
        ILoader loaderService,
        IIdNormalizationHelper idNormalizationHelper,
        IMetricsCollector metrics,
        IFactFeedbackLoader factFeedbackLoader,
        IDimensionKeyResolver dimensionKeyResolver,
        IOptions<FeedbackOptions> options) : IFeedbackPipelineExecutor
    {
        /// <inheritdoc />
        public async Task ExecuteAsync(IAsyncEnumerable<RawFeedback> sourceStream, MasterDataCache cache, CancellationToken cancellationToken)
        {
            var pipelineBuilder = new OLTPPipelineBuilder(loaderService, cache, idNormalizationHelper, metrics);
            var olapBuilder = new OlapPipelineBuilder(factFeedbackLoader, dimensionKeyResolver, options);

            var transformBlock = pipelineBuilder.BuildTransformForOLTPBlock();
            var actionBlock = pipelineBuilder.BuildActionForOLTPBlock(cancellationToken);

            var olapTransformBlock = olapBuilder.BuildTransformForOLAPBlock(cancellationToken);
            var olapBatchBlock = olapBuilder.BuildBatchForFactsBlock(cancellationToken);
            var olapFactLoadBlock = olapBuilder.BuildFactLoadBlock(cancellationToken);

            transformBlock.LinkTo(actionBlock, new DataflowLinkOptions { PropagateCompletion = true });
            transformBlock.LinkTo(olapTransformBlock, new DataflowLinkOptions { PropagateCompletion = true });

            olapTransformBlock.LinkTo(olapBatchBlock, new DataflowLinkOptions { PropagateCompletion = true });
            olapBatchBlock.LinkTo(olapFactLoadBlock, new DataflowLinkOptions { PropagateCompletion = true });

            await foreach (var rawFeedback in sourceStream.WithCancellation(cancellationToken))
            {
                await transformBlock.SendAsync(rawFeedback, cancellationToken);
            }

            transformBlock.Complete();
            await Task.WhenAll(actionBlock.Completion, olapFactLoadBlock.Completion);
        }
    }
}
