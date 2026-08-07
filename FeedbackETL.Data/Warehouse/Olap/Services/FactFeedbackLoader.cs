using System.Data;
using FeedbackETL.Data.Warehouse.Olap.Entities;
using FeedbackETL.Data.Shared.Models.Feedback;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using FeedbackETL.Data.Warehouse.Olap.Interfaces;

namespace FeedbackETL.Data.Warehouse.Olap.Services
{
    /// <summary>Inserta lotes de hechos en la tabla FactFeedBacks del almacén OLAP mediante SqlBulkCopy.</summary>
    public class FactFeedbackLoader(IOptions<FeedbackOptions> options) : IFactFeedbackLoader
    {
        private readonly string _connectionString = options.Value.OlapConnectionString;

        /// <inheritdoc />
        public async Task LoadBatchAsync(IEnumerable<FactFeedBack> facts, CancellationToken cancellationToken)
        {
            var batch = facts.Where(f => f is not null).ToList();
            if (batch.Count == 0)
            {
                return;
            }

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            using var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.UseInternalTransaction, null)
            {
                DestinationTableName = "FactFeedBacks",
                BatchSize = batch.Count
            };

            bulkCopy.ColumnMappings.Add("DateKey", "DateKey");
            bulkCopy.ColumnMappings.Add("ProductKey", "ProductKey");
            bulkCopy.ColumnMappings.Add("CustomerKey", "CustomerKey");
            bulkCopy.ColumnMappings.Add("SourceKey", "SourceKey");
            bulkCopy.ColumnMappings.Add("SentimentKey", "SentimentKey");
            bulkCopy.ColumnMappings.Add("CommentId", "CommentID");
            bulkCopy.ColumnMappings.Add("Rating", "Rating");
            bulkCopy.ColumnMappings.Add("SatisfactionScore", "SatisfactionScore");
            bulkCopy.ColumnMappings.Add("IsPositive", "IsPositive");
            bulkCopy.ColumnMappings.Add("IsNeutral", "IsNeutral");
            bulkCopy.ColumnMappings.Add("IsNegative", "IsNegative");
            bulkCopy.ColumnMappings.Add("CommentCount", "CommentCount");
            bulkCopy.ColumnMappings.Add("EtlloadDate", "ETLLoadDate");

            using var dataTable = BuildDataTable(batch);
            await bulkCopy.WriteToServerAsync(dataTable, cancellationToken);
        }

        private static DataTable BuildDataTable(IEnumerable<FactFeedBack> facts)
        {
            var table = new DataTable();
            table.Columns.Add("DateKey", typeof(int));
            table.Columns.Add("ProductKey", typeof(int));
            table.Columns.Add("CustomerKey", typeof(int));
            table.Columns.Add("SourceKey", typeof(int));
            table.Columns.Add("SentimentKey", typeof(byte));
            table.Columns.Add("CommentId", typeof(string));
            table.Columns.Add("Rating", typeof(byte));
            table.Columns.Add("SatisfactionScore", typeof(byte));
            table.Columns.Add("IsPositive", typeof(bool));
            table.Columns.Add("IsNeutral", typeof(bool));
            table.Columns.Add("IsNegative", typeof(bool));
            table.Columns.Add("CommentCount", typeof(int));
            table.Columns.Add("EtlloadDate", typeof(DateTime));

            foreach (var fact in facts)
            {
                table.Rows.Add(
                    fact.DateKey,
                    fact.ProductKey,
                    fact.CustomerKey,
                    fact.SourceKey,
                    fact.SentimentKey,
                    fact.CommentId,
                    (object?)fact.Rating ?? DBNull.Value,
                    (object?)fact.SatisfactionScore ?? DBNull.Value,
                    fact.IsPositive,
                    fact.IsNeutral,
                    fact.IsNegative,
                    fact.CommentCount,
                    (object?)fact.EtlloadDate ?? DBNull.Value);
            }

            return table;
        }
    }
}
