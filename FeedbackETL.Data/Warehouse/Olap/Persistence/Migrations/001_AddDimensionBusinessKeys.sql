SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH('dbo.DimSource', 'SourceID') IS NULL
BEGIN
    ALTER TABLE dbo.DimSource ADD SourceID INT NULL;
END;

EXEC sys.sp_executesql N'
    UPDATE dbo.DimSource
    SET SourceID = TRY_CONVERT(INT, SUBSTRING(FileName, 8, 20))
    WHERE SourceID IS NULL
      AND FileName LIKE ''source-%''
      AND TRY_CONVERT(INT, SUBSTRING(FileName, 8, 20)) IS NOT NULL;';

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_DimSource_SourceID' AND object_id = OBJECT_ID('dbo.DimSource'))
BEGIN
    EXEC sys.sp_executesql N'
        CREATE UNIQUE INDEX UX_DimSource_SourceID
            ON dbo.DimSource(SourceID)
            WHERE SourceID IS NOT NULL;';
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_DimCustomer_Active' AND object_id = OBJECT_ID('dbo.DimCustomer'))
BEGIN
    CREATE UNIQUE INDEX UX_DimCustomer_Active
        ON dbo.DimCustomer(CustomerID)
        WHERE IsActive = 1;
END;

COMMIT TRANSACTION;
