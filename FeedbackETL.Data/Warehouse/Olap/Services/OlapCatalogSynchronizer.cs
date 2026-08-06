using System.Data;
using System.Diagnostics;
using FeedbackETL.Data.Shared.Models.Feedback;
using FeedbackETL.Data.Warehouse.Olap.Contracts;
using FeedbackETL.Data.Warehouse.Olap.Models;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FeedbackETL.Data.Warehouse.Olap.Services;

/// <summary>Sincroniza dimensiones OLAP mediante staging, SqlBulkCopy y operaciones set-based.</summary>
public sealed class OlapCatalogSynchronizer(
    IOptions<FeedbackOptions> options,
    ILogger<OlapCatalogSynchronizer> logger) : IOlapCatalogSynchronizer
{
    private readonly FeedbackOptions _options = options.Value;

    public async Task<DimensionSyncResult> SyncDimensionsAsync(
        FeedbackDateRange dateRange,
        CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        var loadDate = DateOnly.FromDateTime(DateTime.UtcNow);

        await using var oltp = new SqlConnection(_options.OltpConnectionString);
        await using var olap = new SqlConnection(_options.OlapConnectionString);
        await Task.WhenAll(oltp.OpenAsync(cancellationToken), olap.OpenAsync(cancellationToken));

        var products = await ReadProductsAsync(oltp, cancellationToken);
        var customers = await ReadCustomersAsync(oltp, cancellationToken);
        var sources = await ReadSourcesAsync(oltp, cancellationToken);
        var dates = BuildDates(dateRange);
        var sentiments = BuildSentiments();

        await using var transaction = (SqlTransaction)await olap.BeginTransactionAsync(cancellationToken);
        try
        {
            await EnsureCompatibleSchemaAsync(olap, transaction, cancellationToken);
            await CreateStageTablesAsync(olap, transaction, cancellationToken);
            await BulkWriteAsync(olap, transaction, "#StageProducts", products, cancellationToken);
            await BulkWriteAsync(olap, transaction, "#StageCustomers", customers, cancellationToken);
            await BulkWriteAsync(olap, transaction, "#StageSources", sources, cancellationToken);
            await BulkWriteAsync(olap, transaction, "#StageDates", dates, cancellationToken);
            await BulkWriteAsync(olap, transaction, "#StageSentiments", sentiments, cancellationToken);
            var changes = await MergeDimensionsAsync(olap, transaction, loadDate, cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            var result = new DimensionSyncResult(
                changes.Products,
                changes.Customers,
                changes.Sources,
                changes.Dates,
                changes.Sentiments,
                products.Rows.Count + customers.Rows.Count + sources.Rows.Count + dates.Rows.Count + sentiments.Rows.Count,
                Stopwatch.GetElapsedTime(started));

            logger.LogInformation(
                "Dimensiones sincronizadas en {Elapsed:F2}s. Insertadas: P={ProductInserts}, C={CustomerInserts}, S={SourceInserts}, D={DateInserts}, Sent={SentimentInserts}; clientes expirados={Expired}.",
                result.Duration.TotalSeconds,
                result.Products.Inserted,
                result.Customers.Inserted,
                result.Sources.Inserted,
                result.Dates.Inserted,
                result.Sentiments.Inserted,
                result.Customers.Expired);

            return result;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

    }

    private static async Task<DataTable> ReadProductsAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT p.Id, p.Name, COALESCE(c.Name, N'Desconocida')
            FROM dbo.Products p
            LEFT JOIN dbo.Categories c ON c.Id = p.CategoryId;
            """;
        return await ReadTableAsync(
            connection,
            sql,
            [("ProductID", typeof(int)), ("Name", typeof(string)), ("Category", typeof(string))],
            cancellationToken);
    }

    private static async Task<DataTable> ReadCustomersAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        return await ReadTableAsync(
            connection,
            "SELECT Id, Name, Email FROM dbo.Customers;",
            [("CustomerID", typeof(int)), ("Name", typeof(string)), ("Email", typeof(string))],
            cancellationToken);
    }

    private static async Task<DataTable> ReadSourcesAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT s.Id, LEFT(st.Name, 20), LEFT(st.Name, 20), CONCAT('source-', s.Id), CAST(s.UploadAt AS date)
            FROM dbo.Sources s
            JOIN dbo.SourceTypes st ON st.Id = s.SourceTypeId;
            """;
        return await ReadTableAsync(
            connection,
            sql,
            [
                ("SourceID", typeof(int)),
                ("Channel", typeof(string)),
                ("SourceType", typeof(string)),
                ("FileName", typeof(string)),
                ("LoadDate", typeof(DateTime))
            ],
            cancellationToken);
    }

    private static async Task<DataTable> ReadTableAsync(
        SqlConnection connection,
        string sql,
        (string Name, Type Type)[] columns,
        CancellationToken cancellationToken)
    {
        var table = CreateTable(columns);
        await using var command = new SqlCommand(sql, connection) { CommandTimeout = 120 };
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var values = new object[reader.FieldCount];
            reader.GetValues(values);
            table.Rows.Add(values);
        }
        return table;
    }

    private static DataTable BuildDates(FeedbackDateRange range)
    {
        var table = CreateTable(
            ("DateKey", typeof(int)), ("FullDate", typeof(DateTime)), ("Day", typeof(byte)),
            ("Month", typeof(byte)), ("MonthName", typeof(string)), ("Quarter", typeof(byte)),
            ("Year", typeof(short)), ("YearMonth", typeof(int)), ("YearQuarter", typeof(string)),
            ("WeekDay", typeof(byte)), ("WeekDayName", typeof(string)), ("IsWeekend", typeof(bool)));

        for (var date = range.Start; date <= range.End; date = date.AddDays(1))
        {
            var quarter = (byte)((date.Month - 1) / 3 + 1);
            table.Rows.Add(
                date.Year * 10000 + date.Month * 100 + date.Day,
                date.ToDateTime(TimeOnly.MinValue),
                (byte)date.Day,
                (byte)date.Month,
                date.ToString("MMMM", System.Globalization.CultureInfo.InvariantCulture),
                quarter,
                (short)date.Year,
                date.Year * 100 + date.Month,
                $"{date.Year}-Q{quarter}",
                (byte)((int)date.DayOfWeek + 1),
                date.ToString("dddd", System.Globalization.CultureInfo.InvariantCulture),
                date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday);
        }
        return table;
    }

    private static DataTable BuildSentiments()
    {
        var table = CreateTable(
            ("SentimentKey", typeof(byte)), ("Sentiment", typeof(string)),
            ("Description", typeof(string)), ("NumericValue", typeof(byte)));
        table.Rows.Add((byte)0, "Unknown", "Sentiment not available", (byte)0);
        table.Rows.Add((byte)1, "Positive", "Favorable customer opinion", (byte)3);
        table.Rows.Add((byte)2, "Neutral", "Neutral opinion", (byte)2);
        table.Rows.Add((byte)3, "Negative", "Unfavorable customer opinion", (byte)1);
        return table;
    }

    private static async Task EnsureCompatibleSchemaAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        // SQL Server compiles a complete command before executing it. Keep the
        // ALTER in its own command so subsequent statements can bind SourceID.
        const string addSourceIdSql = """
            IF COL_LENGTH('dbo.DimSource', 'SourceID') IS NULL
                ALTER TABLE dbo.DimSource ADD SourceID INT NULL;
            """;
        await ExecuteAsync(connection, transaction, addSourceIdSql, cancellationToken);

        const string indexesSql = """
            UPDATE dbo.DimSource
            SET SourceID = TRY_CONVERT(INT, SUBSTRING(FileName, 8, 20))
            WHERE SourceID IS NULL AND FileName LIKE 'source-%'
              AND TRY_CONVERT(INT, SUBSTRING(FileName, 8, 20)) IS NOT NULL;

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_DimSource_SourceID' AND object_id = OBJECT_ID('dbo.DimSource'))
                CREATE UNIQUE INDEX UX_DimSource_SourceID ON dbo.DimSource(SourceID) WHERE SourceID IS NOT NULL;

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_DimCustomer_Active' AND object_id = OBJECT_ID('dbo.DimCustomer'))
                CREATE UNIQUE INDEX UX_DimCustomer_Active ON dbo.DimCustomer(CustomerID) WHERE IsActive = 1;
            """;
        await ExecuteAsync(connection, transaction, indexesSql, cancellationToken);
    }

    private static async Task CreateStageTablesAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = """
            CREATE TABLE #StageProducts (ProductID INT PRIMARY KEY, Name VARCHAR(150), Category VARCHAR(50));
            CREATE TABLE #StageCustomers (CustomerID INT PRIMARY KEY, Name VARCHAR(150), Email VARCHAR(200));
            CREATE TABLE #StageSources (SourceID INT PRIMARY KEY, Channel VARCHAR(20), SourceType VARCHAR(20), FileName VARCHAR(100), LoadDate DATE);
            CREATE TABLE #StageDates (DateKey INT PRIMARY KEY, FullDate DATE, Day TINYINT, Month TINYINT, MonthName VARCHAR(20), Quarter TINYINT, Year SMALLINT, YearMonth INT, YearQuarter VARCHAR(7), WeekDay TINYINT, WeekDayName VARCHAR(15), IsWeekend BIT);
            CREATE TABLE #StageSentiments (SentimentKey TINYINT PRIMARY KEY, Sentiment VARCHAR(15), Description VARCHAR(100), NumericValue TINYINT);
            """;
        await ExecuteAsync(connection, transaction, sql, cancellationToken);
    }

    private async Task BulkWriteAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        string destination,
        DataTable table,
        CancellationToken cancellationToken)
    {
        using var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.CheckConstraints, transaction)
        {
            DestinationTableName = destination,
            BatchSize = Math.Max(1, _options.DimensionBatchSize),
            BulkCopyTimeout = 120
        };

        foreach (DataColumn column in table.Columns)
            bulkCopy.ColumnMappings.Add(column.ColumnName, column.ColumnName);
        await bulkCopy.WriteToServerAsync(table, cancellationToken);
    }

    private static async Task<DimensionChanges> MergeDimensionsAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        DateOnly loadDate,
        CancellationToken cancellationToken)
    {
        const string sql = """
            DECLARE @ProductActions TABLE ([Action] NVARCHAR(10));
            DECLARE @SourceActions TABLE ([Action] NVARCHAR(10));
            DECLARE @SentimentActions TABLE ([Action] NVARCHAR(10));
            DECLARE @CustomerUpdated INT = 0, @CustomerExpired INT = 0, @CustomerInserted INT = 0, @DateInserted INT = 0;

            MERGE dbo.DimProduct WITH (HOLDLOCK) AS target
            USING #StageProducts AS source ON target.ProductID = source.ProductID
            WHEN MATCHED AND (target.Name <> source.Name OR target.Category <> source.Category)
                THEN UPDATE SET Name = source.Name, Category = source.Category, LoadDate = SYSUTCDATETIME()
            WHEN NOT MATCHED THEN
                INSERT (ProductID, Name, Category, LoadDate)
                VALUES (source.ProductID, source.Name, source.Category, SYSUTCDATETIME())
            OUTPUT $action INTO @ProductActions;

            UPDATE target
            SET Name = source.Name, Email = source.Email
            FROM dbo.DimCustomer target
            JOIN #StageCustomers source ON source.CustomerID = target.CustomerID
            WHERE target.IsActive = 1 AND target.StartDate = @LoadDate
              AND (target.Name <> source.Name OR target.Email <> source.Email);
            SET @CustomerUpdated = @@ROWCOUNT;

            UPDATE target
            SET EndDate = DATEADD(day, -1, @LoadDate), IsActive = 0
            FROM dbo.DimCustomer target
            JOIN #StageCustomers source ON source.CustomerID = target.CustomerID
            WHERE target.IsActive = 1 AND target.StartDate < @LoadDate
              AND (target.Name <> source.Name OR target.Email <> source.Email);
            SET @CustomerExpired = @@ROWCOUNT;

            INSERT dbo.DimCustomer
                (CustomerID, Name, Email, StartDate, EndDate, IsActive, Country, Age, CustomerType, Segment)
            SELECT source.CustomerID, source.Name, source.Email, @LoadDate, NULL, 1,
                   previous.Country, previous.Age, previous.CustomerType, previous.Segment
            FROM #StageCustomers source
            OUTER APPLY (
                SELECT TOP (1) history.Country, history.Age, history.CustomerType, history.Segment
                FROM dbo.DimCustomer history
                WHERE history.CustomerID = source.CustomerID
                ORDER BY history.CustomerKey DESC
            ) previous
            WHERE NOT EXISTS (
                SELECT 1 FROM dbo.DimCustomer active
                WHERE active.CustomerID = source.CustomerID AND active.IsActive = 1);
            SET @CustomerInserted = @@ROWCOUNT;

            MERGE dbo.DimSource WITH (HOLDLOCK) AS target
            USING #StageSources AS source ON target.SourceID = source.SourceID
            WHEN MATCHED AND (
                target.Channel <> source.Channel OR target.SourceType <> source.SourceType OR
                target.FileName <> source.FileName OR target.LoadDate <> source.LoadDate)
                THEN UPDATE SET Channel = source.Channel, SubChannel = NULL, SourceType = source.SourceType,
                                FileName = source.FileName, LoadDate = source.LoadDate
            WHEN NOT MATCHED THEN
                INSERT (SourceID, Channel, SubChannel, SourceType, FileName, LoadDate)
                VALUES (source.SourceID, source.Channel, NULL, source.SourceType, source.FileName, source.LoadDate)
            OUTPUT $action INTO @SourceActions;

            INSERT dbo.DimDate
                (DateKey, FullDate, Day, Month, MonthName, Quarter, Year, YearMonth, YearQuarter, WeekDay, WeekDayName, IsWeekend)
            SELECT s.DateKey, s.FullDate, s.Day, s.Month, s.MonthName, s.Quarter, s.Year,
                   s.YearMonth, s.YearQuarter, s.WeekDay, s.WeekDayName, s.IsWeekend
            FROM #StageDates s
            WHERE NOT EXISTS (SELECT 1 FROM dbo.DimDate d WHERE d.DateKey = s.DateKey);
            SET @DateInserted = @@ROWCOUNT;

            MERGE dbo.DimSentiment WITH (HOLDLOCK) AS target
            USING #StageSentiments AS source ON target.SentimentKey = source.SentimentKey
            WHEN MATCHED AND (
                target.Sentiment <> source.Sentiment OR target.Description <> source.Description OR
                target.NumericValue <> source.NumericValue)
                THEN UPDATE SET Sentiment = source.Sentiment, Description = source.Description, NumericValue = source.NumericValue
            WHEN NOT MATCHED THEN INSERT (SentimentKey, Sentiment, Description, NumericValue)
                VALUES (source.SentimentKey, source.Sentiment, source.Description, source.NumericValue)
            OUTPUT $action INTO @SentimentActions;

            SELECT
                (SELECT COUNT(*) FROM @ProductActions WHERE [Action] = 'INSERT'),
                (SELECT COUNT(*) FROM @ProductActions WHERE [Action] = 'UPDATE'),
                @CustomerInserted, @CustomerUpdated, @CustomerExpired,
                (SELECT COUNT(*) FROM @SourceActions WHERE [Action] = 'INSERT'),
                (SELECT COUNT(*) FROM @SourceActions WHERE [Action] = 'UPDATE'),
                @DateInserted,
                (SELECT COUNT(*) FROM @SentimentActions WHERE [Action] = 'INSERT'),
                (SELECT COUNT(*) FROM @SentimentActions WHERE [Action] = 'UPDATE');
            """;

        await using var command = new SqlCommand(sql, connection, transaction) { CommandTimeout = 180 };
        command.Parameters.Add("@LoadDate", SqlDbType.Date).Value = loadDate.ToDateTime(TimeOnly.MinValue);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            throw new InvalidOperationException("La sincronización no devolvió métricas de cambios.");

        return new DimensionChanges(
            new DimensionChangeCount(reader.GetInt32(0), reader.GetInt32(1)),
            new DimensionChangeCount(reader.GetInt32(2), reader.GetInt32(3), reader.GetInt32(4)),
            new DimensionChangeCount(reader.GetInt32(5), reader.GetInt32(6)),
            new DimensionChangeCount(reader.GetInt32(7), 0),
            new DimensionChangeCount(reader.GetInt32(8), reader.GetInt32(9)));
    }

    private static DataTable CreateTable(params (string Name, Type Type)[] columns)
    {
        var table = new DataTable();
        foreach (var column in columns)
            table.Columns.Add(column.Name, column.Type);
        return table;
    }

    private static async Task ExecuteAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        string sql,
        CancellationToken cancellationToken)
    {
        await using var command = new SqlCommand(sql, connection, transaction) { CommandTimeout = 180 };
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private sealed record DimensionChanges(
        DimensionChangeCount Products,
        DimensionChangeCount Customers,
        DimensionChangeCount Sources,
        DimensionChangeCount Dates,
        DimensionChangeCount Sentiments);
}
