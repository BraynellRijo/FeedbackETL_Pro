using FeedbackETL.Data.Warehouse.Olap.Entities;
using FeedbackETL.Data.Warehouse.Olap.Contracts;
using FeedbackETL.Data.Shared.Models.Feedback;
using FeedbackETL.Data.Warehouse.Olap.Models;
using Microsoft.Extensions.Options;
using System.Threading.Tasks.Dataflow;

namespace FeedbackETL.Data.Application.Pipelines
{
    /// <summary>Construye los bloques de TPL Dataflow que transforman <see cref="ProcessedFeedback"/> en <see cref="FactFeedBack"/> y cargan hechos y dimensiones en el almacén OLAP.</summary>
    public class OlapPipelineBuilder(
        IFactFeedbackLoader factFeedbackLoader,
        IDimensionKeyResolver dimensionKeyResolver,
        IOptions<FeedbackOptions> options)
    {
        private readonly int _batchSize = options.Value.OlapBatchSize;

        /// <summary>Construye un <see cref="TransformBlock{TInput,TOutput}"/> que resuelve las claves de dimensión y proyecta un feedback procesado hacia la tabla de hechos OLAP.</summary>
        public TransformBlock<ProcessedFeedback, FactFeedBack> BuildTransformForOLAPBlock(CancellationToken cancellationToken)
        {
            return new TransformBlock<ProcessedFeedback, FactFeedBack>((processedFeedback) =>
            {
                OlapDimensionKeys keys = new()
                {
                    ProductKey = dimensionKeyResolver.ResolveProduct(processedFeedback.ProductId),
                    CustomerKey = dimensionKeyResolver.ResolveCustomer(processedFeedback.CustomerId),
                    SourceKey = dimensionKeyResolver.ResolveSource(processedFeedback.SourceId),
                    DateKey = dimensionKeyResolver.ResolveDate(DateOnly.FromDateTime(processedFeedback.FeedbackDate)),
                    SentimentKey = dimensionKeyResolver.ResolveSentiment(processedFeedback.Sentiment)
                };

                return new FactFeedBack
                {
                    DateKey = keys.DateKey,
                    ProductKey = keys.ProductKey,
                    CustomerKey = keys.CustomerKey,
                    SourceKey = keys.SourceKey,
                    SentimentKey = keys.SentimentKey,
                    CommentId = NormalizeCommentId(processedFeedback.OriginalExternalId),
                    Rating = processedFeedback.Rating,
                    SatisfactionScore = processedFeedback.Rating is byte rating ? (byte)(rating * 10) : null,
                    IsPositive = IsPositive(processedFeedback.Sentiment),
                    IsNeutral = IsNeutral(processedFeedback.Sentiment),
                    IsNegative = IsNegative(processedFeedback.Sentiment),
                    CommentCount = CountWords(processedFeedback.Comment),
                    EtlloadDate = DateTime.UtcNow
                };
            }, new ExecutionDataflowBlockOptions
            {
                MaxDegreeOfParallelism = Environment.ProcessorCount,
                CancellationToken = cancellationToken
            });
        }

        /// <summary>Construye un <see cref="BatchBlock{TInput}"/> que agrupa hechos OLAP en lotes del tamaño configurado para la carga eficiente.</summary>
        public BatchBlock<FactFeedBack> BuildBatchForFactsBlock(CancellationToken cancellationToken)
        {
            return new BatchBlock<FactFeedBack>(_batchSize, new GroupingDataflowBlockOptions
            {
                Greedy = true,
                CancellationToken = cancellationToken
            });
        }

        /// <summary>Construye un <see cref="ActionBlock{TInput}"/> que carga cada lote de hechos en la tabla de hechos OLAP mediante BulkCopy.</summary>
        public ActionBlock<FactFeedBack[]> BuildFactLoadBlock(CancellationToken cancellationToken)
        {
            return new ActionBlock<FactFeedBack[]>(async (facts) =>
            {
                await factFeedbackLoader.LoadBatchAsync(facts, cancellationToken);
            }, new ExecutionDataflowBlockOptions
            {
                MaxDegreeOfParallelism = 1,
                CancellationToken = cancellationToken
            });
        }

        private static string NormalizeCommentId(string originalExternalId)
        {
            string id = string.IsNullOrWhiteSpace(originalExternalId) ? Guid.NewGuid().ToString("N") : originalExternalId;
            return id.Length > 20 ? id[..20] : id;
        }

        private static bool IsPositive(string sentiment)
        {
            return !string.IsNullOrWhiteSpace(sentiment)
                && sentiment.Contains("Positivo", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsNeutral(string sentiment)
        {
            return string.IsNullOrWhiteSpace(sentiment)
                || sentiment.Contains("Neutral", StringComparison.OrdinalIgnoreCase)
                || sentiment.Contains("Neutro", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsNegative(string sentiment)
        {
            return !string.IsNullOrWhiteSpace(sentiment)
                && sentiment.Contains("Negativo", StringComparison.OrdinalIgnoreCase);
        }

        private static int CountWords(string comment)
        {
            if (string.IsNullOrWhiteSpace(comment))
            {
                return 1;
            }

            return comment.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        }
    }
}
