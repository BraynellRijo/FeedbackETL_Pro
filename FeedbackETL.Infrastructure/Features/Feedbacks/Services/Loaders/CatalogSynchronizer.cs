using System.Text;
using System.Globalization;
using System.Data;
using CsvHelper;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Data.SqlClient;
using FeedbackETL.Core.Interfaces.Services;
using FeedbackETL.Core.Interfaces.Helpers;
using FeedbackETL.Infrastructure.Features.Feedbacks.Mapping.FeedbackMaps;
using FeedbackETL.Core.Models.Feedback;
using FeedbackETL.Infrastructure.Features.Models.CSV;

namespace FeedbackETL.Infrastructure.Features.Feedbacks.Services.Loaders
{
    /// <summary>Sincroniza las tablas de datos maestros (Products, Categories, Customers, SourceTypes, Sources) desde archivos CSV hacia la base de datos OLTP usando operaciones bulk y sentencias MERGE.</summary>
    public class CatalogSynchronizer(
        IOptions<FeedbackOptions> options, 
        ILogger<CatalogSynchronizer> logger,
        ICSVReaderHelper csvReaderHelper) : ICatalogSynchronizer
    {
        private readonly string _connectionString = options.Value.ConnectionString;
        private readonly string _sourcePath = options.Value.CSVPaths["SourceData"];
        private readonly string _customersPath = options.Value.CSVPaths["Customers"];
        private readonly string _productsPath = options.Value.CSVPaths["Products"];
        private readonly ICSVReaderHelper _csvReaderHelper = csvReaderHelper;

        public async Task SynchronizeMastersAsync(CancellationToken cancellationToken)
        {
            logger.LogInformation("Iniciando sincronización de datos maestros (OLTP)...");

            await using SqlConnection connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);
            await using SqlTransaction transaction = connection.BeginTransaction();

            try
            {
                // Productos y Categorías (Lectura única en memoria)
                var productRecords = await _csvReaderHelper.ReadRecordsWithMappingAsync<CSVProductRow>(_productsPath, cancellationToken);
                await SyncProductsAndCategoriesAsync(connection, transaction, productRecords, cancellationToken);

                // Clientes (Carga masiva ultra rápida con BulkCopy)
                await SyncCustomersBulkAsync(connection, transaction, cancellationToken);

                // Tipos de Fuentes y Fuentes (Lectura única en memoria)
                var sourceRecords = await _csvReaderHelper.ReadRecordsWithMappingAsync<CSVDataSourceRow>(_sourcePath, cancellationToken);
                await SyncSourcesAndSourceTypesAsync(connection, transaction, sourceRecords, cancellationToken);

                // Registros de Respaldo en caso de inconsistencias (Fallback)
                await EnsureFallBackRecordsAsync(connection, transaction, cancellationToken);

                await transaction.CommitAsync(cancellationToken);
                logger.LogInformation("Sincronización de catálogos completada exitosamente.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(cancellationToken);
                logger.LogError(ex, "Error crítico durante la sincronización. Se aplicó Rollback de seguridad.");
                throw;
            }
        }

        private async Task SyncProductsAndCategoriesAsync(SqlConnection connection, SqlTransaction transaction, IList<CSVProductRow> productRecords, CancellationToken cancellationToken)
        {
            var categories = productRecords
                .Select(p => p.CategoryName)
                .Distinct()
                .Where(c => !string.IsNullOrEmpty(c))
                .ToList();

            if (categories.Any())
            {
                StringBuilder catBuilder = new StringBuilder("MERGE INTO Categories AS Target USING (VALUES ");
                for (int i = 0; i < categories.Count; i++)
                {
                    catBuilder.Append($"(@c{i}){(i == categories.Count - 1 ? "" : ",")}");
                }
                catBuilder.Append(") AS Source (Name) ON Target.Name = Source.Name WHEN NOT MATCHED THEN INSERT (Name) VALUES (Source.Name);");

                await using var catCommand = new SqlCommand(catBuilder.ToString(), connection, transaction);
                for (int i = 0; i < categories.Count; i++)
                {
                    catCommand.Parameters.AddWithValue($"@c{i}", categories[i]);
                }
                await catCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            string productQuery = @"
                SET IDENTITY_INSERT Products ON;
                MERGE INTO Products AS Target
                USING (SELECT @Id AS Id, @Name AS Name, @CategoryName AS CategoryName) AS Source
                ON Target.Id = Source.Id
                WHEN MATCHED THEN
                    UPDATE SET Target.Name = Source.Name,
                               Target.CategoryId = (SELECT Id FROM Categories WHERE Name = Source.CategoryName)
                WHEN NOT MATCHED THEN
                    INSERT (Id, CategoryId, Name) 
                        VALUES (Source.Id, (SELECT Id FROM Categories WHERE Name = Source.CategoryName), Source.Name);
                SET IDENTITY_INSERT Products OFF;";

            foreach (var chunk in productRecords.Chunk(100))
            {
                await using SqlCommand cmd = new SqlCommand();
                cmd.Connection = connection;
                cmd.Transaction = transaction;
                StringBuilder sb = new StringBuilder();

                for (int i = 0; i < chunk.Length; i++)
                {
                    sb.AppendLine(productQuery
                        .Replace("@Id", $"@Id{i}")
                        .Replace("@Name", $"@Name{i}")
                        .Replace("@CategoryName", $"@CategoryName{i}"));

                    cmd.Parameters.AddWithValue($"@Id{i}", chunk[i].Id);
                    cmd.Parameters.AddWithValue($"@Name{i}", chunk[i].Name);
                    cmd.Parameters.AddWithValue($"@CategoryName{i}", chunk[i].CategoryName);
                }
                cmd.CommandText = sb.ToString();
                await cmd.ExecuteNonQueryAsync(cancellationToken);
            }
        }

        private async Task SyncCustomersBulkAsync(SqlConnection connection, SqlTransaction transaction, CancellationToken cancellationToken)
        {
            CheckFilePath(_customersPath);

            string createTempTable = "CREATE TABLE #TempCustomers (Id INT, Name NVARCHAR(100), Email NVARCHAR(150));";
            await using (var cmd = new SqlCommand(createTempTable, connection, transaction))
            {
                await cmd.ExecuteNonQueryAsync(cancellationToken);
            }

            using var reader = new StreamReader(_customersPath, Encoding.UTF8);
            using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);
            csv.Context.RegisterClassMap<CustomerMap>();
            using var dataReader = new CsvDataReader(csv);

            using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
            {
                bulkCopy.DestinationTableName = "#TempCustomers";

                bulkCopy.ColumnMappings.Add("IdCliente", "Id");
                bulkCopy.ColumnMappings.Add("Nombre", "Name");
                bulkCopy.ColumnMappings.Add("Email", "Email");


                await bulkCopy.WriteToServerAsync(dataReader, cancellationToken);
            }

            string mergeQuery = @"
            SET IDENTITY_INSERT Customers ON;
            MERGE INTO Customers AS Target
            USING #TempCustomers AS Source
                ON Target.Id = Source.Id
            WHEN MATCHED THEN
               UPDATE SET Target.Name = Source.Name, Target.Email = Source.Email
            WHEN NOT MATCHED THEN
               INSERT (Id, Name, Email) VALUES (Source.Id, Source.Name, Source.Email);
            SET IDENTITY_INSERT Customers OFF;
            DROP TABLE #TempCustomers;";

            await using (var cmd = new SqlCommand(mergeQuery, connection, transaction))
            {
                await cmd.ExecuteNonQueryAsync(cancellationToken);
            }
        }

        private async Task SyncSourcesAndSourceTypesAsync(SqlConnection connection, SqlTransaction transaction, IList<CSVDataSourceRow> dataSourceRecords, CancellationToken cancellationToken)
        {
            var uniqueTypes = dataSourceRecords
               .Select(p => p.SourceType)
               .Distinct()
               .Where(c => !string.IsNullOrEmpty(c))
               .ToList();

            if (uniqueTypes.Any())
            {
                StringBuilder typeBuilder = new StringBuilder("MERGE INTO SourceTypes AS Target USING (VALUES ");
                for (int i = 0; i < uniqueTypes.Count; i++) typeBuilder.Append($"(@t{i}){(i == uniqueTypes.Count - 1 ? "" : ",")}");
                typeBuilder.Append(") AS Source (Name) ON Target.Name = Source.Name WHEN NOT MATCHED THEN INSERT (Name) VALUES (Source.Name);");

                await using var cmdTypes = new SqlCommand(typeBuilder.ToString(), connection, transaction);
                for (int i = 0; i < uniqueTypes.Count; i++) cmdTypes.Parameters.AddWithValue($"@t{i}", uniqueTypes[i]);
                await cmdTypes.ExecuteNonQueryAsync(cancellationToken);
            }

            string sourceQuery = @"
                SET IDENTITY_INSERT Sources ON;
                MERGE INTO Sources AS Target
                USING (SELECT @Id AS Id, @SourceType AS SourceType, @LoadDate AS LoadDate) AS Source
                   ON Target.Id = Source.Id
                WHEN MATCHED THEN 
                    UPDATE SET Target.SourceTypeId = (SELECT Id FROM SourceTypes WHERE Name = Source.SourceType), 
                               Target.UploadAt = Source.LoadDate
                WHEN NOT MATCHED THEN 
                    INSERT (Id, SourceTypeId, UploadAt) 
                        VALUES (Source.Id, (SELECT Id FROM SourceTypes WHERE Name = Source.SourceType), Source.LoadDate);
                SET IDENTITY_INSERT Sources OFF;";

            foreach (var chunk in dataSourceRecords.Chunk(100))
            {
                await using SqlCommand cmd = new SqlCommand();
                cmd.Connection = connection;
                cmd.Transaction = transaction;
                StringBuilder sb = new StringBuilder();

                for (int i = 0; i < chunk.Length; i++)
                {
                    sb.AppendLine(sourceQuery
                        .Replace("@Id", $"@Id{i}")
                        .Replace("@SourceType", $"@SourceType{i}")
                        .Replace("@LoadDate", $"@LoadDate{i}"));

                    cmd.Parameters.AddWithValue($"@Id{i}", int.Parse(chunk[i].Id.Replace("F", "")));
                    cmd.Parameters.AddWithValue($"@SourceType{i}", chunk[i].SourceType);
                    cmd.Parameters.AddWithValue($"@LoadDate{i}", chunk[i].LoadDate);
                }
                cmd.CommandText = sb.ToString();
                await cmd.ExecuteNonQueryAsync(cancellationToken);
            }
        }

        private async Task EnsureFallBackRecordsAsync(SqlConnection connection, SqlTransaction transaction, CancellationToken cancellationToken)
        {
            string fallbackQuery = @"
                -- Customers
                IF NOT EXISTS (SELECT 1 FROM Customers WHERE Id = -1)
                BEGIN
                    SET IDENTITY_INSERT Customers ON;
                    INSERT INTO Customers (Id, Name, Email) VALUES (-1, 'Usuario Desconocido', 'unknown@etl.com');
                    SET IDENTITY_INSERT Customers OFF;                
                END;

                IF NOT EXISTS (SELECT 1 FROM Categories WHERE Name = 'Desconocida')
                BEGIN
                    INSERT INTO Categories (Name) VALUES ('Desconocida');
                END;

                -- Products
                IF NOT EXISTS (SELECT 1 FROM Products WHERE Id = -1)
                BEGIN
                    SET IDENTITY_INSERT Products ON;
                    INSERT INTO Products (Id, CategoryId, Name) 
                    VALUES (-1, (SELECT Id FROM Categories WHERE Name = 'Desconocida'), 'Producto Desconocido');
                    SET IDENTITY_INSERT Products OFF;                
                END;

                -- Sources Data
                IF NOT EXISTS (SELECT 1 FROM SourceTypes WHERE Name = 'Desconocido')
                BEGIN
                    SET IDENTITY_INSERT SourceTypes ON;
                    INSERT INTO SourceTypes (Id, Name) VALUES (-1, 'Desconocido');
                    SET IDENTITY_INSERT SourceTypes OFF;
                END;

                IF NOT EXISTS (SELECT 1 FROM Sources WHERE Id = -1)
                BEGIN
                    SET IDENTITY_INSERT dbo.Sources ON; 
                    INSERT INTO dbo.Sources (Id, SourceTypeId, UploadAt) 
                    VALUES (-1, (SELECT Id FROM SourceTypes WHERE Name = 'Desconocido'), GETDATE());
                    SET IDENTITY_INSERT dbo.Sources OFF;
                END;";

            await using var cmd = new SqlCommand(fallbackQuery, connection, transaction);
            await cmd.ExecuteNonQueryAsync(cancellationToken);
        }


        // Metodo auxiliar validación de rutas
        private void CheckFilePath(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) throw new ArgumentException("Ruta no puede ser nula.", nameof(filePath));
            if (!File.Exists(filePath)) throw new FileNotFoundException("Archivo no encontrado.", filePath);
        }
    }
}