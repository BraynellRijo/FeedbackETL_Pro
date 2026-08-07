using System.Diagnostics;
using System.Diagnostics.Metrics;
using FeedbackETL.Data.Shared.Interfaces.Services;

namespace FeedbackETL.Data.Shared.Observability;

/// <summary>Implementación de <see cref="IMetricsCollector"/> usando contadores e histogramas de <see cref="System.Diagnostics.Metrics"/>.</summary>
public sealed class MetricsCollector : IMetricsCollector, IDisposable
{
    private readonly Meter _meter;
    private readonly Counter<int> _extractedCounter;
    private readonly Counter<int> _processedCounter;
    private readonly Counter<int> _loadedCounter;
    private readonly Histogram<double> _pipelineDuration;
    private readonly Counter<int> _errorCounter;

    /// <summary>Crea el meter y todos los instrumentos bajo el nombre de meter "FeedbackETL".</summary>
    public MetricsCollector()
    {
        _meter = new Meter("FeedbackETL", "1.0.0");

        _extractedCounter = _meter.CreateCounter<int>(
            "etl.records.extracted", "records", "Total raw records extracted per source");

        _processedCounter = _meter.CreateCounter<int>(
            "etl.records.processed", "records", "Total feedback records transformed");

        _loadedCounter = _meter.CreateCounter<int>(
            "etl.records.loaded", "records", "Total feedback records loaded to DB");

        _pipelineDuration = _meter.CreateHistogram<double>(
            "etl.pipeline.duration", "seconds", "Pipeline full-run duration");

        _errorCounter = _meter.CreateCounter<int>(
            "etl.errors", "errors", "Total pipeline errors by step");
    }

    /// <inheritdoc />
    public void RecordExtracted(string sourceType, int count = 1)
    {
        _extractedCounter.Add(count, new KeyValuePair<string, object?>("source", sourceType));
    }

    /// <inheritdoc />
    public void RecordProcessed(int count = 1)
    {
        _processedCounter.Add(count);
    }

    /// <inheritdoc />
    public void RecordLoaded(int count = 1)
    {
        _loadedCounter.Add(count);
    }

    /// <inheritdoc />
    public void RecordError(string step)
    {
        _errorCounter.Add(1, new KeyValuePair<string, object?>("step", step));
    }

    /// <inheritdoc />
    public IDisposable MeasurePipelineDuration()
    {
        return new DurationTracker(_pipelineDuration);
    }

    /// <summary>Libera el meter subyacente.</summary>
    public void Dispose()
    {
        _meter.Dispose();
    }

    /// <summary>Mide el tiempo transcurrido usando <see cref="Stopwatch"/> y lo registra en un histograma al disponerlo.</summary>
    private sealed class DurationTracker : IDisposable
    {
        private readonly Histogram<double> _histogram;
        private readonly long _start;

        public DurationTracker(Histogram<double> histogram)
        {
            _histogram = histogram;
            _start = Stopwatch.GetTimestamp();
        }

        public void Dispose()
        {
            var elapsed = Stopwatch.GetElapsedTime(_start);
            _histogram.Record(elapsed.TotalSeconds);
        }
    }
}
