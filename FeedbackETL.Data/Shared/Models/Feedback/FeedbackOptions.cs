namespace FeedbackETL.Data.Shared.Models.Feedback
{
    /// <summary>Opciones de configuración vinculadas desde la sección <c>FeedBackOptions</c> de appsettings.</summary>
    public class FeedbackOptions
    {
        /// <summary>Nombre de la sección de configuración en appsettings.json.</summary>
        public const string SectionName = "FeedBackOptions";

        /// <summary>Cadena de conexión a SQL Server para la base de datos OLTP.</summary>
        public string OltpConnectionString { get; set; }

        /// <summary>Cadena de conexión a SQL Server para la base de datos OLAP (almacén de datos).</summary>
        public string OlapConnectionString { get; set; }

        /// <summary>Tamaño de lote para la carga de hechos OLAP (BulkCopy).</summary>
        public int OlapBatchSize { get; set; } = 1000;

        /// <summary>Tamaño máximo de lote para cargas masivas de catálogos y dimensiones.</summary>
        public int DimensionBatchSize { get; set; } = 5000;

        public int FeedbackBatchSize { get; set; } = 5000;

        public int DimensionStartYear { get; set; } = DateTime.UtcNow.Year - 1;

        public int DimensionEndYear { get; set; } = DateTime.UtcNow.Year + 1;

        /// <summary>Diccionario de nombres lógicos de origen a rutas de archivo CSV.</summary>
        public Dictionary<string, string> CSVPaths { get; init; }
    }
}
