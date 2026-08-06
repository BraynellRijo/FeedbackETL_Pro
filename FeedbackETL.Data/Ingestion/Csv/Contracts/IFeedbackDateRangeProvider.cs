using FeedbackETL.Data.Warehouse.Olap.Models;

namespace FeedbackETL.Data.Ingestion.Csv.Contracts;

public interface IFeedbackDateRangeProvider
{
    Task<FeedbackDateRange> GetRangeAsync(CancellationToken cancellationToken);
}
