using System.Data;

namespace FeedbackETL.Data.Shared.Interfaces.Helpers
{
    /// <summary>
    /// Define los métodos para la lectura y procesamiento de archivos CSV, 
    /// abstrayendo las librerías de terceros de las capas del dominio.
    /// </summary>
    public interface ICSVReaderHelper
    {
        /// <summary>
        /// Lee un archivo CSV completo y lo mapea automáticamente a una lista del modelo especificado,
        /// asumiendo coincidencia directa entre los encabezados del CSV y las propiedades de C#.
        /// </summary>
        /// <typeparam name="T">El tipo del modelo record/clase al que se mapearán los registros.</typeparam>
        /// <param name="filePath">La ruta física del archivo CSV en el disco.</param>
        /// <param name="cancellationToken">Token de cancelación para abortar la operación asíncrona.</param>
        /// <returns>Una lista de tipo <typeparamref name="T"/> con los registros procesados.</returns>
        Task<IList<T>> ReadRecordsAsync<T>(string filePath, CancellationToken cancellationToken);

        /// <summary>
        /// Devuelve un lector de datos (<see cref="IDataReader"/>) configurado para cargas masivas (Bulk Copy),
        /// asumiendo coincidencia directa entre los encabezados del CSV y las columnas destino.
        /// </summary>
        /// <typeparam name="T">El tipo del modelo que representa la estructura del archivo.</typeparam>
        /// <param name="filePath">La ruta física del archivo CSV en el disco.</param>
        /// <returns>Un objeto <see cref="IDataReader"/> listo para ser transmitido a la base de datos.</returns>
        IDataReader GetDataReader<T>(string filePath);

        /// <summary>
        /// Lee un archivo CSV completo y aplica un mapeo de infraestructura explícito para traducir 
        /// los encabezados del archivo hacia las propiedades del modelo de C#.
        /// </summary>
        /// <typeparam name="T">El tipo del modelo record/clase al que se mapearán los registros.</typeparam>
        /// <param name="filePath">La ruta física del archivo CSV en el disco.</param>
        /// <param name="cancellationToken">Token de cancelación para abortar la operación asíncrona.</param>
        /// <returns>Una lista de tipo <typeparamref name="T"/> con los registros mapeados y procesados.</returns>
        Task<IList<T>> ReadRecordsWithMappingAsync<T>(string filePath, CancellationToken cancellationToken);

        /// <summary>
        /// Devuelve un lector de datos (<see cref="IDataReader"/>) aplicando un mapeo de infraestructura explícito,
        /// optimizado para transmitir flujos de datos masivos que tienen nombres de columnas diferentes a la base de datos.
        /// </summary>
        /// <typeparam name="T">El tipo del modelo que representa la estructura del archivo.</typeparam>
        /// <param name="filePath">La ruta física del archivo CSV en el disco.</param>
        /// <returns>Un objeto <see cref="IDataReader"/> configurado con sus respectivas reglas de mapeo.</returns>
        IDataReader GetDataReaderWithMapping<T>(string filePath);
    }
}