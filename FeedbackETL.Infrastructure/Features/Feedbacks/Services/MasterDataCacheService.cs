using FeedbackETL.Core.Interfaces.Services;
using FeedbackETL.Core.Models.Feedback;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace FeedbackETL.Infrastructure.Features.Feedbacks.Services
{
    /// <summary>Carga los diccionarios de datos maestros (productos, clientes, fuentes) desde la base de datos OLTP a una caché en memoria para el paso de transformación.</summary>
    public class MasterDataCacheService(IOptions<FeedbackOptions> options) : IMasterDataCacheService
    {
        private readonly string _connectionString = options.Value.ConnectionString;

        /// <inheritdoc />
        public async Task<MasterDataCache> LoadCacheAsync(CancellationToken cancellationToken)
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
        
            MasterDataCache dataCache = new MasterDataCache
            {
                Products = await LoadDictionaryAsync(connection, "SELECT CAST(Id AS NVARCHAR(50)), Id FROM Products", cancellationToken),
                Customers = await LoadDictionaryAsync(connection, "SELECT CAST(Id AS NVARCHAR(50)), Id FROM Customers", cancellationToken),
                Sources = await LoadDictionaryAsync(connection, "SELECT Name, Id FROM SourceTypes", cancellationToken)
            };

            return dataCache;
        }

        private async Task<Dictionary<string, int>> LoadDictionaryAsync(SqlConnection connection, string query, CancellationToken cancellationToken)
        {
            var dict = new Dictionary<string, int>();
            await using var command = new SqlCommand(query, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                dict.TryAdd(reader.GetString(0), reader.GetInt32(1));
            }
            return dict;
        }
    }
}
