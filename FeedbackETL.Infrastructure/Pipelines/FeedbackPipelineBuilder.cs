using FeedbackETL.Core.Interfaces.Helpers;
using FeedbackETL.Core.Interfaces.Services;
using FeedbackETL.Core.Interfaces.Services.Loaders;
using FeedbackETL.Core.Models.Feedback;
using System.Threading.Tasks.Dataflow;

namespace FeedbackETL.Infrastructure.Pipelines
{
    /// <summary>Construye bloques de TPL Dataflow que transforman <see cref="RawFeedback"/> en <see cref="ProcessedFeedback"/> y los cargan en la base de datos.</summary>
    public class FeedbackPipelineBuilder(
        IFeedbackLoader feedbackLoader,
        MasterDataCache cache,
        IIdNormalizationHelper idNormalizationHelper,
        IMetricsCollector metrics)
    {
        /// <summary>Construye un <see cref="TransformBlock{TInput,TOutput}"/> que normaliza el feedback en crudo usando la caché de datos maestros y normalización de IDs.</summary>
        public TransformBlock<RawFeedback, ProcessedFeedback> BuildTransformForOLTPBlock()
        {
            return new TransformBlock<RawFeedback, ProcessedFeedback>(async (rawFeedback) =>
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
                MaxDegreeOfParallelism = Environment.ProcessorCount
            });
        }

        /// <summary>Construye un <see cref="ActionBlock{TInput}"/> que persiste cada feedback procesado a través del <see cref="IFeedbackLoader"/>.</summary>
        public ActionBlock<ProcessedFeedback> BuildActionForOLTPBlock(CancellationToken cancellationToken)
        {
            return new ActionBlock<ProcessedFeedback>(async (processedFeedback) =>
            {
                await feedbackLoader.LoadFeedbackAsync(processedFeedback, cancellationToken);
            }, new ExecutionDataflowBlockOptions { MaxDegreeOfParallelism = 4, CancellationToken = cancellationToken });
        }
    }
}
