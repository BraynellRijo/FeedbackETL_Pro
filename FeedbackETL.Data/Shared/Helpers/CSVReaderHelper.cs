using CsvHelper;
using CsvHelper.Configuration;
using FeedbackETL.Data.Shared.Interfaces.Helpers;
using System.Data;
using System.Globalization;
using System.Text;

namespace FeedbackETL.Data.Shared.Helpers
{
    /// <summary>Lee archivos CSV usando CsvHelper, soportando tanto mapeo directo como traducción de columnas personalizada basada en ClassMap.</summary>
    public class CSVReaderHelper : ICSVReaderHelper
    {
        private readonly ICsvMapperFactory _csvMapperFactory;

        /// <summary>Crea un nuevo lector con la fábrica de mapeos dada.</summary>
        public CSVReaderHelper(ICsvMapperFactory csvMapperFactory)
        {
            _csvMapperFactory = csvMapperFactory;
        }

        public async Task<IList<T>> ReadRecordsAsync<T>(string filePath, CancellationToken cancellationToken)
        {
            using var csv = OpenCsvReader<T>(filePath, hasMapping: false);
            var records = new List<T>();
            await foreach (var record in csv.GetRecordsAsync<T>(cancellationToken))
            {
                records.Add(record);
            }
            return records;
        }

        public IDataReader GetDataReader<T>(string filePath)
        {
            var csv = OpenCsvReader<T>(filePath, hasMapping: false);
            return new CsvDataReader(csv);
        }

        public async Task<IList<T>> ReadRecordsWithMappingAsync<T>(string filePath, CancellationToken cancellationToken)
        {
            using var csv = OpenCsvReader<T>(filePath, hasMapping: true);
            var records = new List<T>();
            await foreach (var record in csv.GetRecordsAsync<T>(cancellationToken))
            {
                records.Add(record);
            }
            return records;
        }

        public IDataReader GetDataReaderWithMapping<T>(string filePath)
        {
            var csv = OpenCsvReader<T>(filePath, hasMapping: true);
            return new CsvDataReader(csv);
        }

        private CsvReader OpenCsvReader<T>(string filePath, bool hasMapping)
        {
            ValidateFilePath(filePath);

            var reader = new StreamReader(filePath, Encoding.UTF8);
            var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

            if (hasMapping)
            {
                try
                {
                    var map = (ClassMap<T>)_csvMapperFactory.GetMap(typeof(T));
                    csv.Context.RegisterClassMap(map);
                }
                catch (Exception)
                {
                    csv.Dispose();
                    throw;
                }
            }

            return csv;
        }

        /// <summary>
        /// Realiza validaciones estructurales básicas sobre las rutas de los archivos antes de inicializar flujos I/O.
        /// </summary>
        private void ValidateFilePath(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentException("La ruta del archivo no puede ser nula o vacía.", nameof(filePath));

            if (!File.Exists(filePath))
                throw new FileNotFoundException("Archivo CSV de datos maestros no encontrado.", filePath);
        }
    }
}
