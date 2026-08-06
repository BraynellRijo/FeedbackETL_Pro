namespace FeedbackETL.Data.Shared.Models.Feedback
{
    /// <summary>Caché en memoria de los diccionarios de datos maestros usados para resolver identificadores externos durante el paso de transformación.</summary>
    public class MasterDataCache
    {
        /// <summary>Mapea clave de cliente (string Id) al Id interno de base de datos.</summary>
        public IReadOnlyDictionary<string, int> Customers { get; init; } = new Dictionary<string, int>();
        /// <summary>Mapea clave de producto (string Id) al Id interno de base de datos.</summary>
        public IReadOnlyDictionary<string, int> Products { get; init; } = new Dictionary<string, int>();
        /// <summary>Mapea nombre de tipo de fuente al Id interno de base de datos.</summary>
        public IReadOnlyDictionary<string, int> Sources{ get; init; } = new Dictionary<string, int>();
    }
}
