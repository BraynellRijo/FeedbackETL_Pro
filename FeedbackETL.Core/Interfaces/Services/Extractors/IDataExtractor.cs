namespace FeedbackETL.Core.Interfaces.Services.Extractors
{
    /// <summary>Interfaz universal para extraer datos desde cualquier fuente (CSV, base de datos, API).</summary>
    /// <typeparam name="T">El tipo de registros que produce el extractor.</typeparam>
    public interface IDataExtractor<T>
    {
        /// <summary>Extrae registros como un flujo asíncrono.</summary>
        /// <param name="cancellationToken">Token para cancelar la extracción.</param>
        IAsyncEnumerable<T> ExtractAsync(CancellationToken cancellationToken);
    }
}