using FeedbackETL.Data.Warehouse.Olap.Models;

namespace FeedbackETL.Data.Warehouse.Olap.Interfaces;

public interface IDimensionKeyCacheProvider
{
    DimensionKeyCache Current { get; }
    Task<DimensionKeyCache> RefreshAsync(CancellationToken cancellationToken);
}
