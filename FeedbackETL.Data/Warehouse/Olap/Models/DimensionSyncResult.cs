namespace FeedbackETL.Data.Warehouse.Olap.Models;

public sealed record DimensionChangeCount(int Inserted, int Updated, int Expired = 0);

/// <summary>Resumen de una sincronización masiva de dimensiones.</summary>
public sealed record DimensionSyncResult(
    DimensionChangeCount Products,
    DimensionChangeCount Customers,
    DimensionChangeCount Sources,
    DimensionChangeCount Dates,
    DimensionChangeCount Sentiments,
    int TotalStaged,
    TimeSpan Duration);
