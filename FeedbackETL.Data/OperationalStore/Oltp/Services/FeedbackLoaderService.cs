using System.Data;
using FeedbackETL.Data.OperationalStore.Oltp.Interfaces;
using FeedbackETL.Data.Shared.Interfaces.Services;
using FeedbackETL.Data.Shared.Models.Feedback;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace FeedbackETL.Data.OperationalStore.Oltp.Services;

/// <summary>Carga feedback en OLTP mediante staging y operaciones set-based.</summary>
public sealed class FeedbackLoaderService(
    IOptions<FeedbackOptions> options,
    IMetricsCollector metrics) : ILoader
{
    private readonly FeedbackOptions _options = options.Value;

    public async Task LoadBatchAsync(
        IReadOnlyCollection<ProcessedFeedback> feedback,
        CancellationToken cancellationToken)
    {
        if (feedback.Count == 0)
            return;

        await using var connection = new SqlConnection(_options.OltpConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            await ExecuteAsync(connection, transaction, """
                CREATE TABLE #StageFeedback (
                    OriginalExternalId NVARCHAR(100) NOT NULL PRIMARY KEY,
                    ProductId INT NOT NULL,
                    CustomerId INT NOT NULL,
                    SourceId INT NOT NULL,
                    FeedbackDate DATETIME NOT NULL,
                    Comment NVARCHAR(MAX) NULL,
                    Rating TINYINT NULL,
                    Sentiment NVARCHAR(50) NULL);
                """, cancellationToken);

            var table = BuildTable(feedback);
            using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.CheckConstraints, transaction)
            {
                DestinationTableName = "#StageFeedback",
                BatchSize = feedback.Count,
                BulkCopyTimeout = 120
            })
            {
                foreach (DataColumn column in table.Columns)
                    bulkCopy.ColumnMappings.Add(column.ColumnName, column.ColumnName);
                await bulkCopy.WriteToServerAsync(table, cancellationToken);
            }

            await ExecuteAsync(connection, transaction, """
                UPDATE target
                SET ProductId = source.ProductId,
                    CustomerId = source.CustomerId,
                    SourceId = source.SourceId,
                    FeedbackDate = source.FeedbackDate,
                    Comment = source.Comment,
                    Rating = source.Rating,
                    Sentiment = source.Sentiment
                FROM dbo.Feedback target
                JOIN #StageFeedback source ON source.OriginalExternalId = target.OriginalExternalId;

                INSERT dbo.Feedback
                    (OriginalExternalId, ProductId, CustomerId, SourceId, FeedbackDate, Comment, Rating, Sentiment)
                SELECT source.OriginalExternalId, source.ProductId, source.CustomerId, source.SourceId,
                       source.FeedbackDate, source.Comment, source.Rating, source.Sentiment
                FROM #StageFeedback source
                WHERE NOT EXISTS (
                    SELECT 1 FROM dbo.Feedback target
                    WHERE target.OriginalExternalId = source.OriginalExternalId);
                """, cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            foreach (var _ in feedback)
                metrics.RecordLoaded();
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            metrics.RecordError("load.database_error");
            throw;
        }
    }

    private static DataTable BuildTable(IEnumerable<ProcessedFeedback> rows)
    {
        var table = new DataTable();
        table.Columns.Add("OriginalExternalId", typeof(string));
        table.Columns.Add("ProductId", typeof(int));
        table.Columns.Add("CustomerId", typeof(int));
        table.Columns.Add("SourceId", typeof(int));
        table.Columns.Add("FeedbackDate", typeof(DateTime));
        table.Columns.Add("Comment", typeof(string));
        table.Columns.Add("Rating", typeof(byte));
        table.Columns.Add("Sentiment", typeof(string));

        foreach (var row in rows)
            table.Rows.Add(
                row.OriginalExternalId, row.ProductId, row.CustomerId, row.SourceId,
                row.FeedbackDate, (object?)row.Comment ?? DBNull.Value,
                row.Rating.HasValue ? row.Rating.Value : DBNull.Value,
                string.IsNullOrWhiteSpace(row.Sentiment) ? DBNull.Value : row.Sentiment);
        return table;
    }

    private static async Task ExecuteAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(sql, connection, transaction) { CommandTimeout = 120 };
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
