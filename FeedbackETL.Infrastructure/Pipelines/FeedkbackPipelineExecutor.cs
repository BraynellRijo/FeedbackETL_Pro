using FeedbackETL.Application.Interfaces;
using FeedbackETL.Core.Interfaces.Helpers;
using FeedbackETL.Core.Interfaces.Services;
using FeedbackETL.Core.Interfaces.Services.Loaders;
using FeedbackETL.Core.Models.Feedback;
using System.Threading.Tasks.Dataflow;

namespace FeedbackETL.Infrastructure.Pipelines
{
    /// <summary>Orquesta el pipeline de Dataflow: construye los bloques de transformación y acción, los enlaza y alimenta el flujo de origen.</summary>
    public class FeedbackPipelineExecutor(
        IFeedbackLoader loaderService,
        IIdNormalizationHelper idNormalizationHelper,
        IMetricsCollector metrics) : IFeedbackPipelineExecutor
    {
        /// <inheritdoc />
        public async Task ExecuteAsync(IAsyncEnumerable<RawFeedback> sourceStream, MasterDataCache cache, CancellationToken cancellationToken)
        {
            var pipelineBuilder = new FeedbackPipelineBuilder(loaderService, cache, idNormalizationHelper, metrics);

            var transformBlock = pipelineBuilder.BuildTransformForOLTPBlock();
            var actionBlock = pipelineBuilder.BuildActionForOLTPBlock(cancellationToken);

            transformBlock.LinkTo(actionBlock, new DataflowLinkOptions { PropagateCompletion = true });

            await foreach (var rawFeedback in sourceStream.WithCancellation(cancellationToken))
            {
                await transformBlock.SendAsync(rawFeedback, cancellationToken);
            };

            transformBlock.Complete();
            await actionBlock.Completion;

        }
    }
}
