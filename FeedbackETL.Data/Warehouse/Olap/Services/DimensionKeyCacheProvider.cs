using System.Collections.ObjectModel;
using FeedbackETL.Data.Shared.Models.Feedback;
using FeedbackETL.Data.Warehouse.Olap.Interfaces;
using FeedbackETL.Data.Warehouse.Olap.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace FeedbackETL.Data.Warehouse.Olap.Services;

/// <summary>Carga y publica snapshots inmutables de claves dimensionales.</summary>
public sealed class DimensionKeyCacheProvider(IOptions<FeedbackOptions> options) : IDimensionKeyCacheProvider
{
    private readonly string _connectionString = options.Value.OlapConnectionString;
    private DimensionKeyCache _current = DimensionKeyCache.Empty;

    public DimensionKeyCache Current => Volatile.Read(ref _current);

    public async Task<DimensionKeyCache> RefreshAsync(CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var snapshot = new DimensionKeyCache
        {
            Products = ReadOnly(await ReadIntMapAsync(connection,
                "SELECT ProductID, ProductKey FROM dbo.DimProduct", cancellationToken)),
            Customers = ReadOnly(await ReadIntMapAsync(connection,
                "SELECT CustomerID, CustomerKey FROM dbo.DimCustomer WHERE IsActive = 1", cancellationToken)),
            Sources = ReadOnly(await ReadIntMapAsync(connection,
                "SELECT SourceID, SourceKey FROM dbo.DimSource WHERE SourceID IS NOT NULL", cancellationToken)),
            Dates = new ReadOnlyDictionary<DateOnly, int>(await ReadDateMapAsync(connection, cancellationToken)),
            Sentiments = new ReadOnlyDictionary<string, byte>(await ReadSentimentMapAsync(connection, cancellationToken))
        };

        Validate(snapshot);
        Interlocked.Exchange(ref _current, snapshot);
        return snapshot;
    }

    private static async Task<Dictionary<int, int>> ReadIntMapAsync(
        SqlConnection connection,
        string sql,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<int, int>();
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            result.Add(reader.GetInt32(0), reader.GetInt32(1));
        return result;
    }

    private static async Task<Dictionary<DateOnly, int>> ReadDateMapAsync(
        SqlConnection connection,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<DateOnly, int>();
        await using var command = new SqlCommand("SELECT FullDate, DateKey FROM dbo.DimDate", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            result.Add(DateOnly.FromDateTime(reader.GetDateTime(0)), reader.GetInt32(1));
        return result;
    }

    private static async Task<Dictionary<string, byte>> ReadSentimentMapAsync(
        SqlConnection connection,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<string, byte>(StringComparer.OrdinalIgnoreCase);
        await using var command = new SqlCommand("SELECT Sentiment, SentimentKey FROM dbo.DimSentiment", connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            result.Add(reader.GetString(0), reader.GetByte(1));
        return result;
    }

    private static IReadOnlyDictionary<int, int> ReadOnly(Dictionary<int, int> source) =>
        new ReadOnlyDictionary<int, int>(source);

    private static void Validate(DimensionKeyCache cache)
    {
        if (cache.Products.Count == 0 || cache.Customers.Count == 0 || cache.Sources.Count == 0 || cache.Dates.Count == 0)
            throw new InvalidOperationException("La caché dimensional quedó incompleta después de la sincronización.");
        foreach (var required in new[] { "Unknown", "Positive", "Neutral", "Negative" })
            if (!cache.Sentiments.ContainsKey(required))
                throw new InvalidOperationException($"Falta el sentimiento requerido '{required}'.");
    }
}
