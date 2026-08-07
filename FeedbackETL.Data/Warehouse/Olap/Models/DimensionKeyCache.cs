namespace FeedbackETL.Data.Warehouse.Olap.Models;

/// <summary>Snapshot inmutable de claves naturales a claves sustitutas OLAP.</summary>
public sealed record DimensionKeyCache
{
    public static DimensionKeyCache Empty { get; } = new();

    public IReadOnlyDictionary<int, int> Products { get; init; } = new Dictionary<int, int>();
    public IReadOnlyDictionary<int, int> Customers { get; init; } = new Dictionary<int, int>();
    public IReadOnlyDictionary<int, int> Sources { get; init; } = new Dictionary<int, int>();
    public IReadOnlyDictionary<DateOnly, int> Dates { get; init; } = new Dictionary<DateOnly, int>();
    public IReadOnlyDictionary<string, byte> Sentiments { get; init; } =
        new Dictionary<string, byte>(StringComparer.OrdinalIgnoreCase);
}
