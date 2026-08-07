using FeedbackETL.Data.Shared.Models.Feedback;
using System.Threading.Tasks.Dataflow;
using Microsoft.Extensions.Options;
using FeedbackETL.Data.OperationalStore.Oltp.Interfaces;
using FeedbackETL.Data.Shared.Interfaces.Services;
using FeedbackETL.Data.Shared.Interfaces.Helpers;

namespace FeedbackETL.Data.Application.Pipelines
{
    /// <summary>Construye bloques de TPL Dataflow que transforman <see cref="RawFeedback"/> en <see cref="ProcessedFeedback"/> y los cargan en la base de datos.</summary>
    public class OLTPPipelineBuilder(
        ILoader feedbackLoader,
        MasterDataCache cache,
        IIdNormalizationHelper idNormalizationHelper,
        IMetricsCollector metrics,
        IOptions<FeedbackOptions> options)
    {
        private readonly int _batchSize = Math.Max(1, options.Value.FeedbackBatchSize);
        /// <summary>Construye un <see cref="TransformBlock{TInput,TOutput}"/> que normaliza el feedback en crudo usando la caché de datos maestros y normalización de IDs.</summary>
        public TransformBlock<RawFeedback, ProcessedFeedback> BuildTransformForOLTPBlock()
        {
            return new TransformBlock<RawFeedback, ProcessedFeedback>((rawFeedback) =>
            {
                string cleanProductId = idNormalizationHelper.ExtractNumericId(rawFeedback.RawProductId);
                string cleanCustomerId = idNormalizationHelper.ExtractNumericId(rawFeedback.RawCustomerId);
                string cleanSourceType = idNormalizationHelper.CleanSourceString(rawFeedback.SourceType);

                int productId = cache.Products.TryGetValue(cleanProductId, out int p) ? p : -1;
                int customerId = cache.Customers.TryGetValue(cleanCustomerId, out int c) ? c : -1;
                int sourceId = cache.Sources.TryGetValue(cleanSourceType, out int s) ? s : -1;

                DateTime feedbackDate = DateTime.TryParse(rawFeedback.RawDate, out DateTime parsedDate) ? parsedDate : DateTime.UtcNow;
                byte? rating = byte.TryParse(rawFeedback.RawRating, out byte parsedRating) ? parsedRating : null;

                if (productId == -1 || customerId == -1)
                {
                    metrics.RecordError("transform.missing_master_data");
                }

                ProcessedFeedback processedFeedback = new ProcessedFeedback
                {
                    OriginalExternalId = rawFeedback.OriginalExternalId,
                    ProductId = productId,
                    CustomerId = customerId,
                    SourceId = sourceId,
                    FeedbackDate = feedbackDate,
                    Comment = rawFeedback.Comment,
                    Rating = rating,
                    Sentiment = rawFeedback.RawSentiment ?? ""
                };

                metrics.RecordProcessed();
                return processedFeedback;

            }, 
            new ExecutionDataflowBlockOptions 
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount,
                EnsureOrdered = false,
                BoundedCapacity = _batchSize * 2
            });
        }

        /// <summary>Construye un <see cref="ActionBlock{TInput}"/> que persiste cada feedback procesado a través del <see cref="ILoader"/>.</summary>
        public BatchBlock<ProcessedFeedback> BuildBatchBlock(CancellationToken cancellationToken)
        {
            return new BatchBlock<ProcessedFeedback>(_batchSize, new GroupingDataflowBlockOptions
            {
                Greedy = true,
                BoundedCapacity = _batchSize * 2,
                CancellationToken = cancellationToken
            });
        }

        public ActionBlock<ProcessedFeedback[]> BuildBatchLoadBlock(CancellationToken cancellationToken)
        {
            return new ActionBlock<ProcessedFeedback[]>(
                batch => feedbackLoader.LoadBatchAsync(batch, cancellationToken),
                new ExecutionDataflowBlockOptions
                {
                    MaxDegreeOfParallelism = 1,
                    BoundedCapacity = 2,
                    CancellationToken = cancellationToken
                });
        }
    }
}
