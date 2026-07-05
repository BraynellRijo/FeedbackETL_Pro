using FeedbackETL.Core.Interfaces.Services;
using FeedbackETL.Core.Interfaces.Services.Loaders;
using FeedbackETL.Core.Models.Feedback;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using System.Data;

namespace FeedbackETL.Infrastructure.Features.Feedbacks.Services.Loaders
{
    /// <summary>Carga el feedback transformado en la base de datos OLTP mediante el procedimiento almacenado <c>sp_UpsertFeedback</c>.</summary>
    public class FeedbackLoaderService(
        IOptions<FeedbackOptions> options,
        IMetricsCollector metrics) : IFeedbackLoader
    {
        private readonly string _connectionString = options.Value.ConnectionString;

        public async Task LoadFeedbackAsync(ProcessedFeedback feedback, CancellationToken cancellationToken)
        {
            try
            {
                await using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync(cancellationToken);

                await using var command = new SqlCommand("sp_UpsertFeedback", connection)
                {
                    CommandType = CommandType.StoredProcedure
                };

                command.Parameters.AddWithValue("@OriginalExternalId", feedback.OriginalExternalId);
                command.Parameters.AddWithValue("@ProductId", feedback.ProductId);
                command.Parameters.AddWithValue("@CustomerId", feedback.CustomerId);
                command.Parameters.AddWithValue("@SourceId", feedback.SourceId);
                command.Parameters.AddWithValue("@FeedbackDate", feedback.FeedbackDate);
                command.Parameters.AddWithValue("@Comment", (object)feedback.Comment ?? DBNull.Value);
                command.Parameters.AddWithValue("@Rating", (object)feedback.Rating ?? DBNull.Value);
                command.Parameters.AddWithValue("@Sentiment", (object)feedback.Sentiment ?? DBNull.Value);

                await command.ExecuteNonQueryAsync(cancellationToken);

                metrics.RecordLoaded();
            }
            catch (Exception ex)
            {
                metrics.RecordError("load.database_error");
                throw;
            }
        }

    }
}
