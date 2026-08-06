SET NOCOUNT ON;

IF EXISTS (
    SELECT CustomerID
    FROM dbo.DimCustomer
    WHERE IsActive = 1
    GROUP BY CustomerID
    HAVING COUNT(*) > 1)
    THROW 51001, 'DimCustomer contiene más de una versión activa por cliente.', 1;

IF EXISTS (
    SELECT SourceID
    FROM dbo.DimSource
    WHERE SourceID IS NOT NULL
    GROUP BY SourceID
    HAVING COUNT(*) > 1)
    THROW 51002, 'DimSource contiene SourceID duplicados.', 1;

IF EXISTS (
    SELECT required.Sentiment
    FROM (VALUES ('Unknown'), ('Positive'), ('Neutral'), ('Negative')) required(Sentiment)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.DimSentiment actual WHERE actual.Sentiment = required.Sentiment))
    THROW 51003, 'DimSentiment no contiene todas las semillas requeridas.', 1;

IF EXISTS (
    SELECT 1
    FROM dbo.DimDate currentDate
    WHERE currentDate.FullDate < (SELECT MAX(FullDate) FROM dbo.DimDate)
      AND NOT EXISTS (
          SELECT 1 FROM dbo.DimDate nextDate
          WHERE nextDate.FullDate = DATEADD(day, 1, currentDate.FullDate)))
    THROW 51004, 'DimDate contiene huecos en su rango calendario.', 1;

SELECT 'DimProduct' AS DimensionName, COUNT(*) AS RowCount FROM dbo.DimProduct
UNION ALL SELECT 'DimCustomer', COUNT(*) FROM dbo.DimCustomer
UNION ALL SELECT 'DimSource', COUNT(*) FROM dbo.DimSource
UNION ALL SELECT 'DimDate', COUNT(*) FROM dbo.DimDate
UNION ALL SELECT 'DimSentiment', COUNT(*) FROM dbo.DimSentiment;
