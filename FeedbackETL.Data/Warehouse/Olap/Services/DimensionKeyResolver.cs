using FeedbackETL.Data.Warehouse.Olap.Interfaces;

namespace FeedbackETL.Data.Warehouse.Olap.Services;

/// <summary>Resuelve claves sustitutas exclusivamente desde el snapshot en memoria.</summary>
public sealed class DimensionKeyResolver(IDimensionKeyCacheProvider cacheProvider) : IDimensionKeyResolver
{
    public int ResolveProduct(int productId) => Resolve(cacheProvider.Current.Products, productId, "producto");
    public int ResolveCustomer(int customerId) => Resolve(cacheProvider.Current.Customers, customerId, "cliente");
    public int ResolveSource(int sourceId) => Resolve(cacheProvider.Current.Sources, sourceId, "fuente");
    public int ResolveDate(DateOnly date) => Resolve(cacheProvider.Current.Dates, date, "fecha");

    public byte ResolveSentiment(string? sentiment)
    {
        var canonical = sentiment?.Trim().ToLowerInvariant() switch
        {
            "positive" or "positivo" => "Positive",
            "neutral" or "neutro" => "Neutral",
            "negative" or "negativo" => "Negative",
            _ => "Unknown"
        };
        return Resolve(cacheProvider.Current.Sentiments, canonical, "sentimiento");
    }

    private static TValue Resolve<TKey, TValue>(IReadOnlyDictionary<TKey, TValue> map, TKey key, string dimension)
        where TKey : notnull =>
        map.TryGetValue(key, out var value)
            ? value
            : throw new KeyNotFoundException($"No existe clave dimensional de {dimension} para '{key}'.");
}
