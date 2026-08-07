using FeedbackETL.Data.Ingestion.Csv.Interfaces;
using FeedbackETL.Data.Shared.Models.Feedback;
using FeedbackETL.Data.Warehouse.Olap.Models;
using Microsoft.Extensions.Options;

namespace FeedbackETL.Data.Ingestion.Csv.Services;

/// <summary>Construye el rango de DimDate desde configuración sin releer los CSV.</summary>
public sealed class FeedbackDateRangeProvider(IOptions<FeedbackOptions> options) : IFeedbackDateRangeProvider
{
    private readonly FeedbackOptions _options = options.Value;

    public Task<FeedbackDateRange> GetRangeAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_options.DimensionStartYear < 1 || _options.DimensionEndYear < _options.DimensionStartYear)
            throw new InvalidOperationException("El rango configurado para DimDate no es válido.");

        return Task.FromResult(new FeedbackDateRange(
            new DateOnly(_options.DimensionStartYear, 1, 1),
            new DateOnly(_options.DimensionEndYear, 12, 31)));
    }
}
