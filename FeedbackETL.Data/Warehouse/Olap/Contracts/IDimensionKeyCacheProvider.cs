using FeedbackETL.Data.Warehouse.Olap.Models;

namespace FeedbackETL.Data.Warehouse.Olap.Contracts;

public interface IDimensionKeyCacheProvider
{
    DimensionKeyCache Current { get; }
    Task<DimensionKeyCache> RefreshAsync(CancellationToken cancellationToken);
}
