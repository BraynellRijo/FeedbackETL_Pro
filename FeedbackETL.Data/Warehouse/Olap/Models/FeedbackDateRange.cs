namespace FeedbackETL.Data.Warehouse.Olap.Models;

/// <summary>Rango calendario inclusivo requerido por los archivos de feedback.</summary>
public readonly record struct FeedbackDateRange(DateOnly Start, DateOnly End);
