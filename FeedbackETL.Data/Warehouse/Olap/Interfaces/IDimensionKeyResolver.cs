namespace FeedbackETL.Data.Warehouse.Olap.Interfaces;

public interface IDimensionKeyResolver
{
    int ResolveProduct(int productId);
    int ResolveCustomer(int customerId);
    int ResolveSource(int sourceId);
    int ResolveDate(DateOnly date);
    byte ResolveSentiment(string? sentiment);
}
