using System.Data;
using FeedbackETL.Data.Ingestion.Csv.Models;
using FeedbackETL.Data.OperationalStore.Oltp.Interfaces;
using FeedbackETL.Data.Shared.Interfaces.Helpers;
using FeedbackETL.Data.Shared.Models.Feedback;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FeedbackETL.Data.OperationalStore.Oltp.Services;

/// <summary>Sincroniza catálogos CSV hacia OLTP mediante staging temporal y MERGE set-based.</summary>
public sealed class CatalogSynchronizer(
    IOptions<FeedbackOptions> options,
    ILogger<CatalogSynchronizer> logger,
    ICSVReaderHelper csvReaderHelper) : ICatalogSynchronizer
{
    private readonly FeedbackOptions _options = options.Value;

    public async Task SynchronizeMastersAsync(CancellationToken cancellationToken)
    {
        var products = await csvReaderHelper.ReadRecordsWithMappingAsync<CSVProductRow>(
            _options.CSVPaths["Products"], cancellationToken);
        var customers = await csvReaderHelper.ReadRecordsWithMappingAsync<CSVCustomerRow>(
            _options.CSVPaths["Customers"], cancellationToken);
        var sources = await csvReaderHelper.ReadRecordsWithMappingAsync<CSVDataSourceRow>(
            _options.CSVPaths["SourceData"], cancellationToken);

        Validate(products, customers, sources);

        await using var connection = new SqlConnection(_options.OltpConnectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            await CreateStageTablesAsync(connection, transaction, cancellationToken);
            await BulkWriteAsync(connection, transaction, "#StageProducts", BuildProducts(products), cancellationToken);
            await BulkWriteAsync(connection, transaction, "#StageCustomers", BuildCustomers(customers), cancellationToken);
            await BulkWriteAsync(connection, transaction, "#StageSources", BuildSources(sources), cancellationToken);
            await MergeCatalogsAsync(connection, transaction, cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            logger.LogInformation(
                "Catálogos OLTP sincronizados por lotes: {Products} productos, {Customers} clientes y {Sources} fuentes.",
                products.Count, customers.Count, sources.Count);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static void Validate(
        IEnumerable<CSVProductRow> products,
        IEnumerable<CSVCustomerRow> customers,
        IEnumerable<CSVDataSourceRow> sources)
    {
        if (products.GroupBy(x => x.Id).Any(g => g.Count() > 1))
            throw new InvalidDataException("El catálogo de productos contiene IDs duplicados.");
        if (customers.GroupBy(x => x.Id).Any(g => g.Count() > 1))
            throw new InvalidDataException("El catálogo de clientes contiene IDs duplicados.");
        if (sources.Select(ParseSourceId).GroupBy(x => x).Any(g => g.Count() > 1))
            throw new InvalidDataException("El catálogo de fuentes contiene IDs duplicados.");
    }

    private static async Task CreateStageTablesAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = """
            CREATE TABLE #StageProducts (
                Id INT NOT NULL PRIMARY KEY,
                Name NVARCHAR(150) NOT NULL,
                CategoryName NVARCHAR(100) NOT NULL);
            CREATE TABLE #StageCustomers (
                Id INT NOT NULL PRIMARY KEY,
                Name NVARCHAR(150) NOT NULL,
                Email NVARCHAR(200) NOT NULL);
            CREATE TABLE #StageSources (
                Id INT NOT NULL PRIMARY KEY,
                SourceType NVARCHAR(100) NOT NULL,
                LoadDate DATETIME2 NOT NULL);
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

    private static async Task MergeCatalogsAsync(
        SqlConnection connection,
        SqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = """
            MERGE dbo.Categories WITH (HOLDLOCK) AS target
            USING (SELECT DISTINCT CategoryName AS Name FROM #StageProducts) AS source
                ON target.Name = source.Name
            WHEN NOT MATCHED THEN INSERT (Name) VALUES (source.Name);

            SET IDENTITY_INSERT dbo.Products ON;
            MERGE dbo.Products WITH (HOLDLOCK) AS target
            USING (
                SELECT p.Id, p.Name, c.Id AS CategoryId
                FROM #StageProducts p
                JOIN dbo.Categories c ON c.Name = p.CategoryName
            ) AS source ON target.Id = source.Id
            WHEN MATCHED AND (target.Name <> source.Name OR target.CategoryId <> source.CategoryId)
                THEN UPDATE SET Name = source.Name, CategoryId = source.CategoryId
            WHEN NOT MATCHED THEN
                INSERT (Id, CategoryId, Name) VALUES (source.Id, source.CategoryId, source.Name);
            SET IDENTITY_INSERT dbo.Products OFF;

            SET IDENTITY_INSERT dbo.Customers ON;
            MERGE dbo.Customers WITH (HOLDLOCK) AS target
            USING #StageCustomers AS source ON target.Id = source.Id
            WHEN MATCHED AND (target.Name <> source.Name OR target.Email <> source.Email)
                THEN UPDATE SET Name = source.Name, Email = source.Email
            WHEN NOT MATCHED THEN
                INSERT (Id, Name, Email) VALUES (source.Id, source.Name, source.Email);
            SET IDENTITY_INSERT dbo.Customers OFF;

            MERGE dbo.SourceTypes WITH (HOLDLOCK) AS target
            USING (SELECT DISTINCT SourceType AS Name FROM #StageSources) AS source
                ON target.Name = source.Name
            WHEN NOT MATCHED THEN INSERT (Name) VALUES (source.Name);

            SET IDENTITY_INSERT dbo.Sources ON;
            MERGE dbo.Sources WITH (HOLDLOCK) AS target
            USING (
                SELECT s.Id, st.Id AS SourceTypeId, s.LoadDate
                FROM #StageSources s
                JOIN dbo.SourceTypes st ON st.Name = s.SourceType
            ) AS source ON target.Id = source.Id
            WHEN MATCHED AND (target.SourceTypeId <> source.SourceTypeId OR target.UploadAt <> source.LoadDate)
                THEN UPDATE SET SourceTypeId = source.SourceTypeId, UploadAt = source.LoadDate
            WHEN NOT MATCHED THEN
                INSERT (Id, SourceTypeId, UploadAt) VALUES (source.Id, source.SourceTypeId, source.LoadDate);
            SET IDENTITY_INSERT dbo.Sources OFF;

            IF NOT EXISTS (SELECT 1 FROM dbo.Categories WHERE Name = N'Desconocida')
                INSERT dbo.Categories(Name) VALUES (N'Desconocida');
            IF NOT EXISTS (SELECT 1 FROM dbo.SourceTypes WHERE Name = N'Desconocido')
                INSERT dbo.SourceTypes(Name) VALUES (N'Desconocido');

            IF NOT EXISTS (SELECT 1 FROM dbo.Customers WHERE Id = -1)
            BEGIN
                SET IDENTITY_INSERT dbo.Customers ON;
                INSERT dbo.Customers(Id, Name, Email) VALUES (-1, N'Usuario Desconocido', N'unknown@etl.com');
                SET IDENTITY_INSERT dbo.Customers OFF;
            END;
            IF NOT EXISTS (SELECT 1 FROM dbo.Products WHERE Id = -1)
            BEGIN
                SET IDENTITY_INSERT dbo.Products ON;
                INSERT dbo.Products(Id, CategoryId, Name)
                SELECT -1, Id, N'Producto Desconocido' FROM dbo.Categories WHERE Name = N'Desconocida';
                SET IDENTITY_INSERT dbo.Products OFF;
            END;
            IF NOT EXISTS (SELECT 1 FROM dbo.Sources WHERE Id = -1)
            BEGIN
                SET IDENTITY_INSERT dbo.Sources ON;
                INSERT dbo.Sources(Id, SourceTypeId, UploadAt)
                SELECT -1, Id, SYSUTCDATETIME() FROM dbo.SourceTypes WHERE Name = N'Desconocido';
                SET IDENTITY_INSERT dbo.Sources OFF;
            END;
            """;

        await ExecuteAsync(connection, transaction, sql, cancellationToken);
    }

    private static DataTable BuildProducts(IEnumerable<CSVProductRow> rows)
    {
        var table = CreateTable(("Id", typeof(int)), ("Name", typeof(string)), ("CategoryName", typeof(string)));
        foreach (var row in rows)
            table.Rows.Add(row.Id, row.Name.Trim(), row.CategoryName.Trim());
        return table;
    }

    private static DataTable BuildCustomers(IEnumerable<CSVCustomerRow> rows)
    {
        var table = CreateTable(("Id", typeof(int)), ("Name", typeof(string)), ("Email", typeof(string)));
        foreach (var row in rows)
            table.Rows.Add(row.Id, row.Name.Trim(), row.Email.Trim());
        return table;
    }

    private static DataTable BuildSources(IEnumerable<CSVDataSourceRow> rows)
    {
        var table = CreateTable(("Id", typeof(int)), ("SourceType", typeof(string)), ("LoadDate", typeof(DateTime)));
        foreach (var row in rows)
            table.Rows.Add(ParseSourceId(row), row.SourceType.Trim(), row.LoadDate);
        return table;
    }

    private static int ParseSourceId(CSVDataSourceRow row)
    {
        var digits = new string(row.Id.Where(char.IsDigit).ToArray());
        return int.TryParse(digits, out var id)
            ? id
            : throw new InvalidDataException($"ID de fuente inválido: '{row.Id}'.");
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
        await using var command = new SqlCommand(sql, connection, transaction) { CommandTimeout = 120 };
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
