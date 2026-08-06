using CsvHelper;
using FeedbackETL.Data.Ingestion.Csv.Contracts;
using FeedbackETL.Data.Shared.Models.Feedback;
using FeedbackETL.Data.Warehouse.Olap.Models;
using Microsoft.Extensions.Options;
using System.Globalization;

namespace FeedbackETL.Data.Ingestion.Csv.Services;

/// <summary>Obtiene el rango de fechas leyendo únicamente la columna Fecha de los CSV de feedback.</summary>
public sealed class FeedbackDateRangeProvider(IOptions<FeedbackOptions> options) : IFeedbackDateRangeProvider
{
    private readonly FeedbackOptions _options = options.Value;

    public async Task<FeedbackDateRange> GetRangeAsync(CancellationToken cancellationToken)
    {
        DateTime? minimum = null;
        DateTime? maximum = null;

        foreach (var key in new[] { "Social_Comments", "Surveys", "Web_Reviews" })
        {
            var path = GetRequiredPath(key);
            using var reader = new StreamReader(path);
            using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

            if (!await csv.ReadAsync() || !csv.ReadHeader())
                continue;

            while (await csv.ReadAsync())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!csv.TryGetField<DateTime>("Fecha", out var date))
                    throw new InvalidDataException($"Fecha inválida en '{path}', fila {csv.Parser.Row}.");

                minimum = minimum is null || date < minimum ? date : minimum;
                maximum = maximum is null || date > maximum ? date : maximum;
            }
        }

        if (minimum is null || maximum is null)
            throw new InvalidDataException("Los archivos de feedback no contienen fechas válidas.");

        return new FeedbackDateRange(
            new DateOnly(minimum.Value.Year - 1, 1, 1),
            new DateOnly(maximum.Value.Year + 1, 12, 31));
    }

    private string GetRequiredPath(string key)
    {
        if (!_options.CSVPaths.TryGetValue(key, out var path) || string.IsNullOrWhiteSpace(path))
            throw new InvalidOperationException($"No se configuró la ruta CSV '{key}'.");
        if (!File.Exists(path))
            throw new FileNotFoundException($"No se encontró el archivo CSV '{key}'.", path);
        return path;
    }
}
