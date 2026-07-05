using FeedbackETL.Core.Interfaces.Helpers;
using FeedbackETL.Core.Interfaces.Services;
using FeedbackETL.Core.Interfaces.Services.Extractors;
using FeedbackETL.Core.Models.Feedback;
using FeedbackETL.Infrastructure.Features.Models.CSV;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace FeedbackETL.Infrastructure.Features.Feedbacks.Services.Extractors
{
    /// <summary>Extrae registros de feedback en crudo desde múltiples archivos CSV (Social Comments, Surveys, Web Reviews) con desduplicación y validación.</summary>
    public class CSVFeedbacksExtractor(
        IOptions<FeedbackOptions> options,
        ILogger<CSVFeedbacksExtractor> logger,
        ICSVReaderHelper csvReaderHelper,
        IMetricsCollector metrics) : IDataExtractor<RawFeedback>
    {
        private readonly string _socialCommentsPath = options.Value.CSVPaths["Social_Comments"];
        private readonly string _surveysPath = options.Value.CSVPaths["Surveys"];
        private readonly string _webReviewsPath = options.Value.CSVPaths["Web_Reviews"];
        private readonly ILogger<CSVFeedbacksExtractor> _logger = logger;
        private readonly ICSVReaderHelper _csvReaderHelper = csvReaderHelper;
        private readonly IMetricsCollector _metrics = metrics;
        private readonly ConcurrentDictionary<string, byte> _processedExternalIds = new();

        public async IAsyncEnumerable<RawFeedback> ExtractAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            _logger.LogInformation("Iniciando proceso de extracción de CSV...");

            _logger.LogInformation($"Extrayendo Comentarios Sociales de {_socialCommentsPath}");
            var socialComments = await _csvReaderHelper.ReadRecordsWithMappingAsync<CSVSocialCommentRow>(_socialCommentsPath, cancellationToken);
            var socialCount = 0;

            foreach (var record in socialComments)
            {
                var feedback = MapSocialToRawFeedback(record);
                if(TryRegisterAndValidate(feedback))
                {
                    socialCount++;
                    yield return feedback;
                }
            }
            _metrics.RecordExtracted("Social_Comments", socialCount);

            _logger.LogInformation($"Extrayendo Encuestas de {_surveysPath}");
            var surveys = await _csvReaderHelper.ReadRecordsWithMappingAsync<CSVSurveyRow>(_surveysPath, cancellationToken);
            var surveyCount = 0;

            foreach (var record in surveys)
            {
                var feedback = MapSurveyToRawFeedback(record);
                if (TryRegisterAndValidate(feedback))
                {
                    surveyCount++;
                    yield return feedback;
                }
            }
            _metrics.RecordExtracted("Surveys", surveyCount);

            _logger.LogInformation($"Extrayendo Reseñas Web de {_webReviewsPath}");
            var webReviews = await _csvReaderHelper.ReadRecordsWithMappingAsync<CSVWebReviewRow>(_webReviewsPath, cancellationToken);
            var webCount = 0;

            foreach (var record in webReviews)
            {
                var feedback = MapWebReviewToRawFeedback(record);
                if (TryRegisterAndValidate(feedback))
                {
                    webCount++;
                    yield return feedback;
                }
            }
            _metrics.RecordExtracted("Web_Reviews", webCount);
        }

        private bool TryRegisterAndValidate(RawFeedback record)
        {
            if (string.IsNullOrWhiteSpace(record.OriginalExternalId))
            {
                _logger.LogWarning($"Registro descartado en la extracción por falta de ExternalId. Contenido: {record.Comment}");
                _metrics.RecordError("extraction.missing_external_id");
                return false;
            }

            if (_processedExternalIds.TryAdd(record.OriginalExternalId, 0))
            {
                return true;
            }
            else
            {
                _logger.LogWarning($"Registro duplicado encontrado para ID: {record.OriginalExternalId}");
                _metrics.RecordError("extraction.duplicate");
                return false;
            }
        }

        private RawFeedback MapSocialToRawFeedback(CSVSocialCommentRow row)
        {
            return new RawFeedback 
            { 
                OriginalExternalId = row.CommentId,
                SourceType = "Red Social",
                RawCustomerId = row.CustomerId,
                RawProductId = row.ProductId,
                RawDate = row.Date.ToString("yyyy-MM-dd HH:mm:ss"),
                Comment = row.Comment,
                RawRating = null,   // Redes Sociales no provee rating
                RawSentiment = null // Redes Sociales no provee sentimiento en el origen
            };
        }
        private RawFeedback MapSurveyToRawFeedback(CSVSurveyRow row)
        {
            return new RawFeedback
            {
                OriginalExternalId = row.OpinionId,
                SourceType = "CSV",
                RawCustomerId = row.CustomerId,
                RawProductId = row.ProductId,
                RawDate = row.Date.ToString("yyyy-MM-dd HH:mm:ss"),
                Comment = row.Comment,
                RawRating = row.SatisfactionScore.ToString(),
                RawSentiment = row.Classification

            };
        }
        private RawFeedback MapWebReviewToRawFeedback(CSVWebReviewRow row)
        {
            return new RawFeedback
            {
                OriginalExternalId = row.ReviewId,
                SourceType = "Web",
                RawCustomerId = row.CustomerId,
                RawProductId = row.ProductId,
                RawDate = row.Date.ToString("yyyy-MM-dd HH:mm:ss"),
                Comment = row.Comment,
                RawRating = row.Rating.ToString(),
                RawSentiment = null
            };
        }
    }
}
